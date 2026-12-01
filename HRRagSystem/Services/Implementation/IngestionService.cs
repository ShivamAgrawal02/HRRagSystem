using HRRagSystem.Models;
using HRRagSystem.Services.Interfaces;


namespace HRRagSystem.Services.Implementation
{
    public class IngestionService : IIngestionService
    {
        private readonly IDocumentScanner _documentScanner;
        private readonly IDocumentRepository _documentRepository;
        private readonly IChangeDetector _changeDetector;
        private readonly IVectorRepository _vectorRepository;
        private readonly IPdfReader _pdfReader;
        private readonly ITextCleaner _textCleaner;
        private readonly IChunker _chunker;
        private readonly ILogger<IngestionService> _logger;
        private readonly string _dataFolderPath;
 
        public IngestionService(IDocumentScanner documentScanner, IDocumentRepository documentRepository, IChangeDetector changeDetector,IVectorRepository vectorRepository,IPdfReader pdfReader,ITextCleaner textCleaner, IChunker chunker,IConfiguration configuration, ILogger<IngestionService> logger)
        {
            _documentScanner = documentScanner;
            _documentRepository = documentRepository;
            _changeDetector = changeDetector;
            _vectorRepository = vectorRepository;
            _pdfReader = pdfReader;
            _textCleaner = textCleaner;
            _chunker = chunker;
            _logger = logger;
            _dataFolderPath =  configuration["DataFolderPath"] ?? throw new InvalidOperationException("DataFolderPath is not configured.");
        }

        /// <summary>
        /// Processes a single document through the full pipeline.
        /// On failure, marks the document as Failed and returns false
        /// instead of throwing — so the caller's loop can continue
        /// processing the remaining documents.
        /// </summary>
        private async Task<bool> ProcessDocumentAsync(DocumentInfo document, CancellationToken cancellationToken, bool isUpdateDocument)
        {
            // If the user/app requested cancellation, stop immediately.
            // This is intentionally NOT caught below — cancellation should
            // stop everything, not just one document.
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                //Get Document Path
                var documentPath = Path.Combine(_dataFolderPath, document.RelativePath);
                // Add Document to document repository 
                await _documentRepository.UpsertAsync(document);
                // Extract Text and update Document Status
                var extractedText = await _pdfReader.ExtractTextAsync(documentPath, cancellationToken);
                document.Status = DocumentStatus.Extracted;
                await _documentRepository.UpsertAsync(document);
                //Clean and Update Document Status
                var cleanedText = await _textCleaner.CleanTextAsync(extractedText, cancellationToken);
                document.Status = DocumentStatus.Cleaned;
                await _documentRepository.UpsertAsync(document);
                //Chunking and Update document status
                var chunks = await _chunker.ChunkDocumentAsync(cleanedText, document, cancellationToken);
                if (chunks.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"No chunks generated for {document.RelativePath}");
                }
                document.Status = DocumentStatus.Chunked;
                await _documentRepository.UpsertAsync(document);

                // if isUpdate Document is true then it means we are passing a list of updated document, so delete is old chunks from qdrant for better results
                if (isUpdateDocument)
                {
                    await _vectorRepository.DeleteDocumentAsync(document.DocumentId, cancellationToken);
                }
                // Insert the new Chunks into qdrant
                await _vectorRepository.UpsertChunksAsync(chunks, cancellationToken);

                //Updating Document status
                document.Status = DocumentStatus.Stored;
                document.LastIngestedAtUtc = DateTime.UtcNow;
                await _documentRepository.UpsertAsync(document, cancellationToken);

                return true; // ✅ Document processed successfully
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to process document {RelativePath}",
                    document.RelativePath);

                document.Status = DocumentStatus.Failed;
                await _documentRepository.UpsertAsync(document, cancellationToken);

                return false; 
            }
        }

        public async Task PerformIngestAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var scannedDocuments = await _documentScanner.ScanAsync(cancellationToken);
            var existingDocuments = await _documentRepository.GetAllDocumentsAsync(cancellationToken);
            var ChangedDocuments = await _changeDetector.DetectChangeASync(scannedDocuments, existingDocuments, cancellationToken);
            var updatedDocuments = ChangedDocuments.UpdatedDocuments;
            var newDocuments = ChangedDocuments.NewDocuments;
            var deletedDocuments = ChangedDocuments.DeletedDocuments;

            // Track results so we can log a summary at the end
            int successCount = 0;
            int failCount = 0;
            var failedFiles = new List<string>();

            await _vectorRepository.EnsureCollectionAsync(cancellationToken);

            foreach (var deletedDocument in deletedDocuments)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await _vectorRepository.DeleteDocumentAsync(deletedDocument.DocumentId,cancellationToken);
                await _documentRepository.DeleteAsync(deletedDocument,cancellationToken);
            }

            // Process new documents — each failure is isolated, loop continues
            foreach (var newDocument in newDocuments)
            {
                var success = await ProcessDocumentAsync(newDocument, cancellationToken, false);
                if (success)
                    successCount++;
                else
                {
                    failCount++;
                    failedFiles.Add(newDocument.RelativePath);
                }
            }

            // Process updated documents — same isolation
            foreach (var updatedDocument in updatedDocuments)
            {
                var success = await ProcessDocumentAsync(updatedDocument, cancellationToken, true);
                if (success)
                    successCount++;
                else
                {
                    failCount++;
                    failedFiles.Add(updatedDocument.RelativePath);
                }
            }

            // Log the final summary
            _logger.LogInformation(
                "Ingestion complete: {Deleted} deleted, {Success} succeeded, {Failed} failed",
                deletedDocuments.Count, successCount, failCount);

            if (failedFiles.Count > 0)
            {
                _logger.LogWarning(
                    "The following documents failed: {FailedFiles}",
                    string.Join(", ", failedFiles));
            }
        }    
    }

}
