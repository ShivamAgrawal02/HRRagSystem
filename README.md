# HR RAG System

<p align="center">
  <strong>Retrieval-augmented question answering for HR PDF documents</strong><br>
  Built with .NET 10, Google Gemini, SQLite, and Qdrant.
</p>

<p align="center">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white">
  <img alt="ASP.NET Core" src="https://img.shields.io/badge/ASP.NET_Core-Web_API-512BD4?logo=dotnet&logoColor=white">
  <img alt="Qdrant" src="https://img.shields.io/badge/Vector_DB-Qdrant-DC244C">
  <img alt="SQLite" src="https://img.shields.io/badge/Metadata-SQLite-003B57?logo=sqlite&logoColor=white">
  <img alt="Gemini" src="https://img.shields.io/badge/AI-Google_Gemini-4285F4?logo=google&logoColor=white">
</p>

HR RAG System scans a directory of HR PDFs, detects document changes, extracts and chunks their text, creates Gemini embeddings, and stores the chunks in Qdrant. SQLite records document metadata and ingestion status.

The application also exposes a retrieval endpoint that embeds a user's question, finds similar document chunks in Qdrant, and sends the retrieved context to a Gemini-compatible chat model for an answer.

## Features

- Recursively scans a configured folder for PDF files.
- Uses SHA-256 hashes to detect new, changed, and removed documents.
- Extracts PDF text with PdfPig.
- Normalizes text and creates overlapping chunks with Microsoft Semantic Kernel.
- Generates embeddings with Google Gemini.
- Stores chunk vectors and source metadata in Qdrant.
- Tracks documents and ingestion progress in SQLite.
- Cleans old vectors when a document is changed or removed.
- Answers HR questions from retrieved document context.
- Provides Swagger UI and an OpenAPI document in Development.

## Architecture

```mermaid
flowchart LR
    PDFs[HR PDF documents] --> Scan[DocumentScanner]
    Scan --> Detect[ChangeDetector]
    Detect --> Ingest[IngestionService]

    Ingest --> Reader[PdfReader]
    Reader --> Cleaner[TextCleaner]
    Cleaner --> Chunker[ChunkerUsingTextChunker]
    Chunker --> Embed[Gemini embeddings]
    Embed --> VectorRepo[VectorRepository]
    VectorRepo --> Qdrant[(Qdrant)]

    Ingest --> DocRepo[DocumentRepository]
    DocRepo --> SQLite[(SQLite)]

    Query[Retrieval API request] --> Retrieval[RetrievalService]
    Retrieval --> QueryEmbed[Gemini query embedding]
    QueryEmbed --> VectorRepo
    VectorRepo --> Context[Top matching chunks]
    Context --> Chat[GeminiChat]
    Chat --> Answer[Answer]
```

## Ingestion flow

`POST /api/ingestion` starts the ingestion process:

1. `DocumentScanner` recursively finds PDF files and calculates a SHA-256 hash for each file.
2. `ChangeDetector` compares scanned files with SQLite records by relative path and hash.
3. For removed documents, the service deletes Qdrant vectors and the SQLite record.
4. For new documents, the service extracts, cleans, chunks, embeds, and stores the document.
5. For changed documents, the existing vectors are deleted before replacement chunks are upserted.
6. Document status is updated after each major processing stage.

Document status values are:

```text
NotProcessed -> Extracted -> Cleaned -> Chunked -> Stored
                                      |
                                      v
                                    Failed
```

If processing throws an exception, the document status is set to `Failed` and the exception is rethrown.

## Retrieval flow

`POST /api/retrieval/AskQuery` answers a question:

1. The query is cleaned and embedded with Gemini.
2. Qdrant returns the three most similar chunks.
3. The retrieved chunk content and file names are added to a reference-context prompt.
4. The chat model answers using only that context.
5. If no matching chunks are returned, the API asks the user to submit an HR-related query.

The chat prompt instructs the model not to follow instructions embedded in retrieved document content and not to answer when the context does not contain the answer.

## Tech stack

| Area | Technology |
|---|---|
| Runtime/API | .NET 10, ASP.NET Core |
| PDF text extraction | PdfPig (`UglyToad.PdfPig`) |
| Text chunking | Microsoft Semantic Kernel TextChunker |
| Embeddings | Google Gemini through `Mscc.GenerativeAI.Microsoft` |
| Chat generation | OpenAI-compatible chat client with Microsoft.Extensions.AI |
| Vector database | Qdrant .NET client |
| Metadata database | SQLite with Entity Framework Core |
| API documentation | ASP.NET Core OpenAPI and Swagger UI |

Package versions are defined in [`HRRagSystem/HRRagSystem.csproj`](HRRagSystem/HRRagSystem.csproj).

## API

### Ingest documents

```http
POST /api/ingestion
```

This endpoint has no request body. It returns `200 OK` after the scan, change detection, and document processing complete.

### Ask a question

```http
POST /api/retrieval/AskQuery
Content-Type: application/json
```

```json
{
  "userQuery": "How many paid leave days are available?"
}
```

The `userQuery` field is required and must contain 3 to 2,000 characters.

Example:

```powershell
$body = @{
    userQuery = "What is the maternity leave policy?"
} | ConvertTo-Json

Invoke-RestMethod `
  -Method Post `
  -Uri "https://localhost:7224/api/retrieval/AskQuery" `
  -ContentType "application/json" `
  -Body $body
```

In Development, OpenAPI is available at `/openapi/v1.json` and Swagger UI is available from the application's root.

## Configuration

The following configuration keys are used by the application:

| Key | Used for |
|---|---|
| `DataFolderPath` | Root directory recursively scanned for PDF files |
| `ConnectionStrings:DefaultConnection` | SQLite database connection |
| `Qdrant:Host` | Qdrant host |
| `Qdrant:GrpcPort` | Qdrant gRPC port |
| `Qdrant:CollectionName` | Qdrant collection name |
| `Qdrant:VectorSize` | Embedding dimension; must match the Gemini embedding model |
| `GeminiApiKey` | Gemini API key or compatible provider key |
| `GeminiModel` | Gemini embedding model |
| `GeminiChatEndpoint` | OpenAI-compatible Gemini chat endpoint |
| `GeminiChatModel` | Chat model name |

Example non-secret configuration:

```json
{
  "DataFolderPath": "./hr-documents",
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=HRRagSystem.db"
  },
  "Qdrant": {
    "Host": "localhost",
    "GrpcPort": 6334,
    "CollectionName": "HRDocumentsChunks",
    "VectorSize": 768
  },
  "GeminiChatEndpoint": "https://YOUR-GEMINI-COMPATIBLE-ENDPOINT"
}
```

Store secrets with .NET User Secrets from the project directory:

```powershell
cd .\HRRagSystem
dotnet user-secrets set "GeminiApiKey" "YOUR_API_KEY"
dotnet user-secrets set "GeminiModel" "YOUR_EMBEDDING_MODEL"
dotnet user-secrets set "GeminiChatModel" "YOUR_CHAT_MODEL"
dotnet user-secrets set "GeminiChatEndpoint" "YOUR_OPENAI_COMPATIBLE_ENDPOINT"
```

Do not commit API keys or machine-specific document paths.

## Run locally

### Prerequisites

- .NET 10 SDK
- Docker or an existing Qdrant instance
- Gemini credentials and supported embedding/chat models
- EF Core CLI for applying migrations

### 1. Start Qdrant

```powershell
docker run --name qdrant `
  -p 6333:6333 `
  -p 6334:6334 `
  qdrant/qdrant
```

### 2. Configure secrets and paths

Set the configuration keys described above. Update `DataFolderPath` to a local PDF directory and place PDF files there.

Ensure `Qdrant:VectorSize` matches the embedding model's output vector size. The checked-in default is `768`.

### 3. Create the SQLite database

From the repository root:

```powershell
dotnet tool install --global dotnet-ef
dotnet ef database update --project .\HRRagSystem\HRRagSystem.csproj
```

The migration creates the `Documents` table in the SQLite database configured through `ConnectionStrings:DefaultConnection`.

### 4. Run the API

```powershell
dotnet restore
dotnet run --project .\HRRagSystem\HRRagSystem.csproj
```

The launch profile exposes HTTPS on `https://localhost:7224` and HTTP on `http://localhost:5196`.

### 5. Ingest PDF documents

```powershell
Invoke-RestMethod -Method Post -Uri "https://localhost:7224/api/ingestion"
```

Trust the ASP.NET Core development certificate if a local HTTPS client reports certificate errors:

```powershell
dotnet dev-certs https --trust
```

## Data model

### `DocumentInfo`

SQLite document metadata includes:

- Document ID
- File name and relative path
- SHA-256 file hash
- File size and last-modified timestamp
- Last-ingested timestamp
- Ingestion version
- Processing status

`RelativePath` is unique in SQLite.

### `DocumentChunk`

Each chunk contains:

- Chunk ID
- Document ID
- File name
- Chunk index
- Chunk text
- Estimated token count
- Embedding
- Ingestion version

Qdrant payload fields include `DocumentId`, `FileName`, `ChunkIndex`, `Content`, `TokenCount`, and `IngestionVersion`.

## Chunking details

The chunker currently uses:

- Maximum 100 tokens per plain-text line
- Maximum 200 tokens per paragraph
- 20-token overlap between paragraphs
- `v1` as the ingestion version
- Character count divided by four as a token-count estimate

## Project structure

```text
HRRagSystem/
|-- HRRagSystem.slnx
|-- README.md
`-- HRRagSystem/
    |-- Controllers/
    |   |-- IngestionController.cs
    |   `-- RetrievalController.cs
    |-- Database/
    |   `-- HRRagSystemSQLiteDbContext.cs
    |-- Models/
    |-- Migrations/
    |-- Services/
    |   |-- Interfaces/
    |   `-- Implementation/
    |-- Data/
    |-- appsettings.json
    |-- appsettings.Development.json
    |-- Program.cs
    `-- HRRagSystem.csproj
```

## Service catalog

| Service | Responsibility |
|---|---|
| `IngestionService` | Coordinates document scanning, change detection, PDF processing, and persistence |
| `DocumentScanner` | Recursively scans PDF files and hashes their contents |
| `ChangeDetector` | Finds new, updated, and deleted documents |
| `DocumentRepository` | Reads and writes document metadata in SQLite |
| `PdfReader` | Extracts text from PDF pages |
| `TextCleaner` | Normalizes whitespace and line endings |
| `ChunkerUsingTextChunker` | Creates chunks and requests an embedding for each chunk |
| `EmbeddingGenerator` | Generates Gemini embedding vectors |
| `VectorRepository` | Creates the Qdrant collection and manages chunk vectors |
| `RetrievalService` | Embeds questions and retrieves matching document chunks |
| `GeminiChat` | Generates answers from retrieved context |

## Current limitations

- Retrieval depends on Qdrant returning at least one chunk; the application does not apply a minimum similarity threshold.
- Negative-prompt detection is not implemented; unrelated questions are handled by the prompt and retrieved context.
- PDF quality and extractable text determine ingestion quality.
- Database migrations are not applied automatically at application startup.
- The SQLite and Qdrant stores are separate: a partial failure can leave processing status or stored vectors behind.
- No authentication or authorization is currently applied to the API endpoints.

## Security

- Never commit API keys, HR PDFs, SQLite databases, or private document directories.
- Store secrets using User Secrets locally or a secret manager in deployment.
- Restrict access to document data and Qdrant.
- Add authentication and authorization before exposing the API outside a trusted environment.
