using HRRagSystem.Services.Interfaces;

namespace HRRagSystem.Services.Implementation
{
    public class RetrievalService:IRetrievalService
    {
        private readonly ILogger<RetrievalService> _logger;
        private readonly ITextCleaner _textCleaner;
        private readonly IEmbeddingGenerator _embeddingGenerator;
        private readonly IVectorRepository _vectorRepository;
        private readonly IGeminiChat _geminiChat;

        public RetrievalService(ILogger<RetrievalService> logger,ITextCleaner textCleaner,IEmbeddingGenerator embeddingGenerator,IVectorRepository vectorRepository,IGeminiChat geminiChat)
        {
            _logger = logger;
            _textCleaner = textCleaner;
            _embeddingGenerator = embeddingGenerator;
            _vectorRepository = vectorRepository;
            _geminiChat = geminiChat;

        }

        public  async Task<string> processQueryAsync(string userquery,CancellationToken cancellationToken)
        {
            // clean text
            var cleanedUserQuery = await _textCleaner.CleanTextAsync(userquery,cancellationToken);
            // check for negative prompt 

            // created embeddings
            float[] embeddings = await _embeddingGenerator.GenerateEmbeddingAsync(cleanedUserQuery,cancellationToken);

            // check for context in qdrant 

            var context =  await _vectorRepository.SearchSimilarAsync(embeddings, 3, cancellationToken);

            if (!context.Any())
            {
                return "Please Ask HR related Queries";

            }
            return await _geminiChat.getAnswerFromModel(context, userquery);

        }
    }
}
