<div align="center">

# 📄 HR RAG System

### *Ask your HR documents a question — get an instant, accurate answer.*

An intelligent **Retrieval-Augmented Generation** (RAG) pipeline that reads your company's HR policy PDFs, understands them, and answers employee questions in natural language — powered by Google Gemini AI.

<br/>

<img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white">
<img alt="ASP.NET Core" src="https://img.shields.io/badge/ASP.NET_Core-Web_API-512BD4?style=for-the-badge&logo=dotnet&logoColor=white">
<img alt="Gemini" src="https://img.shields.io/badge/Google_Gemini-AI-4285F4?style=for-the-badge&logo=google&logoColor=white">
<img alt="Qdrant" src="https://img.shields.io/badge/Qdrant-Vector_DB-DC244C?style=for-the-badge">
<img alt="SQLite" src="https://img.shields.io/badge/SQLite-Metadata-003B57?style=for-the-badge&logo=sqlite&logoColor=white">
<img alt="Semantic Kernel" src="https://img.shields.io/badge/Semantic_Kernel-Chunking-742574?style=for-the-badge">

</div>

<br/>

---

## 🤔 What Problem Does This Solve?

Imagine you're a new employee. You have questions:

> *"How many sick leaves do I get?"*
> *"What's the maternity leave policy?"*
> *"Can I work from home on Fridays?"*

The answers are buried somewhere inside 50+ pages of HR policy PDFs. Nobody wants to dig through all that.

**HR RAG System** does the digging for you. It reads every HR PDF your company has, remembers the content, and answers questions instantly — citing the exact source document.

---

## ✨ Key Features

| | Feature | What it does |
|:--:|---|---|
| 📂 | **Auto-scan PDF folder** | Point it at a folder — it finds every PDF, even in subfolders |
| 🔍 | **Smart change detection** | Uses SHA-256 hashing to know which files are new, changed, or deleted — no redundant work |
| 🧹 | **Text extraction & cleanup** | Pulls text from PDFs and cleans up messy formatting |
| ✂️ | **Intelligent chunking** | Splits documents into overlapping pieces so context is never lost at chunk boundaries |
| 🧠 | **AI embeddings** | Converts text chunks into mathematical vectors using Google Gemini |
| 💾 | **Vector storage** | Stores vectors in Qdrant for lightning-fast similarity search |
| 💬 | **Natural language Q&A** | Ask a question in plain English → get an answer with source citations |
| 🛡️ | **Prompt injection protection** | The AI is instructed to treat document content as data, not instructions |

---

## 🏗️ How It Works — The Big Picture

The system has two main workflows: **Ingestion** (learning your documents) and **Retrieval** (answering questions).

### 📥 Ingestion — Teaching the system your HR policies

```mermaid
flowchart LR
    subgraph Input["📂 Your HR PDFs"]
        PDF1["leave-policy.pdf"]
        PDF2["handbook.pdf"]
        PDF3["benefits.pdf"]
    end

    subgraph Scan["🔍 Step 1: Scan & Detect"]
        S1["Find all PDFs"]
        S2["Calculate file hashes"]
        S3["Detect changes"]
    end

    subgraph Process["⚙️ Step 2: Process"]
        P1["Extract text from PDF"]
        P2["Clean & normalize text"]
        P3["Split into chunks"]
    end

    subgraph Store["💾 Step 3: Store"]
        P4["Generate AI embeddings"]
        VDB[("Qdrant\n(Vector DB)")]
        SQL[("SQLite\n(Metadata)")]
    end

    Input --> Scan
    Scan --> Process
    Process --> Store
    P4 --> VDB
    S3 --> SQL

    style Input fill:#E8F5E9,stroke:#43A047,color:#1B5E20
    style Scan fill:#E3F2FD,stroke:#1E88E5,color:#0D47A1
    style Process fill:#FFF3E0,stroke:#FB8C00,color:#E65100
    style Store fill:#F3E5F5,stroke:#8E24AA,color:#4A148C
```

### 💬 Retrieval — Answering your questions

```mermaid
flowchart LR
    subgraph Ask["❓ You Ask"]
        Q["How many sick\nleaves do I get?"]
    end

    subgraph Find["🔍 Step 1: Search"]
        E["Convert question\nto embedding"]
        V[("Qdrant")]
        M["Find top 3\nmatching chunks"]
    end

    subgraph Answer["💬 Step 2: Answer"]
        C["Build context from\nmatched chunks"]
        G["Google Gemini\ngenerates answer"]
        A["✅ You get 12 sick\nleaves per year.\n(Source: leave-policy.pdf)"]
    end

    Ask --> Find
    E --> V --> M
    Find --> Answer

    style Ask fill:#E3F2FD,stroke:#1E88E5,color:#0D47A1
    style Find fill:#FFF3E0,stroke:#FB8C00,color:#E65100
    style Answer fill:#E8F5E9,stroke:#43A047,color:#1B5E20
```

---

## 📊 Document Lifecycle

Every PDF goes through a tracked pipeline. If anything fails, the document is marked `Failed` and the error is logged — no silent corruption.

```mermaid
stateDiagram-v2
    [*] --> NotProcessed : PDF discovered
    NotProcessed --> Extracted : Text pulled from PDF
    Extracted --> Cleaned : Whitespace normalized
    Cleaned --> Chunked : Split into pieces
    Chunked --> Stored : Embedded & saved to Qdrant

    NotProcessed --> Failed : Error
    Extracted --> Failed : Error
    Cleaned --> Failed : Error
    Chunked --> Failed : Error

    Stored --> [*] : ✅ Ready for queries

    classDef success fill:#C8E6C9,stroke:#43A047,color:#1B5E20
    classDef fail fill:#FFCDD2,stroke:#E53935,color:#B71C1C
    classDef progress fill:#BBDEFB,stroke:#1E88E5,color:#0D47A1

    class Stored success
    class Failed fail
    class NotProcessed,Extracted,Cleaned,Chunked progress
```

---

## 🧩 System Architecture

Here's how all the services connect under the hood:

```mermaid
flowchart TB
    subgraph API["🌐 ASP.NET Core Web API"]
        IC["IngestionController\nPOST /api/ingestion"]
        RC["RetrievalController\nPOST /api/retrieval/AskQuery"]
    end

    subgraph Ingestion["📥 Ingestion Pipeline"]
        IS["IngestionService"]
        DS["DocumentScanner"]
        CD["ChangeDetector"]
        PR["PdfReader"]
        TC["TextCleaner"]
        CH["Chunker"]
        EG["EmbeddingGenerator"]
    end

    subgraph Retrieval["💬 Retrieval Pipeline"]
        RS["RetrievalService"]
        GC["GeminiChat"]
    end

    subgraph Storage["💾 Data Stores"]
        VR["VectorRepository"]
        DR["DocumentRepository"]
        QD[("Qdrant\nVector Database")]
        SQ[("SQLite\nMetadata")]
    end

    IC --> IS
    IS --> DS --> CD
    IS --> PR --> TC --> CH --> EG
    EG --> VR
    IS --> DR

    RC --> RS
    RS --> TC
    RS --> EG
    RS --> VR
    RS --> GC

    VR --> QD
    DR --> SQ

    style API fill:#E3F2FD,stroke:#1E88E5,color:#0D47A1
    style Ingestion fill:#FFF3E0,stroke:#FB8C00,color:#E65100
    style Retrieval fill:#E8F5E9,stroke:#43A047,color:#1B5E20
    style Storage fill:#F3E5F5,stroke:#8E24AA,color:#4A148C
```

---

## 🛠️ Tech Stack

| Layer | Technology | Why this choice |
|:--|:--|:--|
| **Runtime** | .NET 10 + ASP.NET Core | High-performance, cross-platform API framework |
| **PDF Parsing** | PdfPig (`UglyToad.PdfPig`) | Pure .NET PDF text extraction — no native dependencies |
| **Text Chunking** | Microsoft Semantic Kernel | Smart overlapping splits that preserve context across chunks |
| **Embeddings** | Google Gemini via `Mscc.GenerativeAI` | State-of-the-art vector embeddings for semantic search |
| **Chat / LLM** | OpenAI-compatible client via `Microsoft.Extensions.AI` | Flexible — works with Gemini's OpenAI-compatible endpoint |
| **Vector Database** | Qdrant | Purpose-built for fast cosine similarity search at scale |
| **Metadata Store** | SQLite + EF Core | Lightweight, zero-config relational storage with migrations |
| **API Docs** | OpenAPI + Swagger UI | Interactive API explorer in development |

---

## 🚀 Getting Started

### Prerequisites

You'll need these installed on your machine:

- ✅ [.NET 10 SDK](https://dotnet.microsoft.com/download)
- ✅ [Docker](https://www.docker.com/) (for Qdrant)
- ✅ A [Google Gemini API key](https://aistudio.google.com/apikey)

### Step 1 — Start the vector database

```powershell
docker run --name qdrant -p 6333:6333 -p 6334:6334 qdrant/qdrant
```

### Step 2 — Configure your secrets

From the project directory, store your API keys safely:

```powershell
cd .\HRRagSystem
dotnet user-secrets set "GeminiApiKey" "YOUR_API_KEY"
dotnet user-secrets set "GeminiModel" "YOUR_EMBEDDING_MODEL"
dotnet user-secrets set "GeminiChatModel" "YOUR_CHAT_MODEL"
dotnet user-secrets set "GeminiChatEndpoint" "YOUR_OPENAI_COMPATIBLE_ENDPOINT"
```

> [!CAUTION]
> **Never commit API keys to source control.** The app uses .NET User Secrets to keep them out of your codebase.

### Step 3 — Set up the database

```powershell
dotnet tool install --global dotnet-ef
dotnet ef database update --project .\HRRagSystem\HRRagSystem.csproj
```

### Step 4 — Add your HR PDFs

Place your PDF files in the folder configured by `DataFolderPath` in `appsettings.json`. The system scans subfolders too.

### Step 5 — Run the API

```powershell
dotnet restore
dotnet run --project .\HRRagSystem\HRRagSystem.csproj
```

The API starts at:
- 🔒 HTTPS: `https://localhost:7224`
- 🌐 HTTP: `http://localhost:5196`
- 📖 Swagger UI: `https://localhost:7224` (in Development mode)

---

## 📡 API Reference

### `POST /api/ingestion` — Ingest documents

Scans the PDF folder, detects changes, and processes everything. No request body needed.

```powershell
Invoke-RestMethod -Method Post -Uri "https://localhost:7224/api/ingestion"
```

**What happens behind the scenes:**

1. 📂 Scans the folder for all PDFs
2. 🔍 Compares file hashes to detect new, changed, and deleted files
3. 🗑️ Removes vectors for deleted/changed documents
4. ⚙️ Processes new/changed PDFs through the full pipeline
5. ✅ Updates document status at each stage

---

### `POST /api/retrieval/AskQuery` — Ask a question

Send a natural language question and get an answer grounded in your HR documents.

**Request:**
```json
{
  "userQuery": "What is the maternity leave policy?"
}
```

**Example:**
```powershell
$body = @{ userQuery = "How many paid leave days are available?" } | ConvertTo-Json

Invoke-RestMethod `
  -Method Post `
  -Uri "https://localhost:7224/api/retrieval/AskQuery" `
  -ContentType "application/json" `
  -Body $body
```

> The `userQuery` must be between 3 and 2,000 characters.

---

## ⚙️ Configuration

All configuration lives in `appsettings.json`. Secrets go in User Secrets.

| Key | What it controls | Example |
|---|---|---|
| `DataFolderPath` | Folder to scan for PDFs | `./hr-documents` |
| `ConnectionStrings:DefaultConnection` | SQLite database path | `Data Source=HRRagSystem.db` |
| `Qdrant:Host` | Qdrant server address | `localhost` |
| `Qdrant:GrpcPort` | Qdrant gRPC port | `6334` |
| `Qdrant:CollectionName` | Name of the vector collection | `HRDocumentsChunks` |
| `Qdrant:VectorSize` | Embedding dimensions (must match your model) | `768` |
| `GeminiApiKey` | 🔐 Your Gemini API key | *(User Secrets)* |
| `GeminiModel` | 🔐 Embedding model name | *(User Secrets)* |
| `GeminiChatModel` | 🔐 Chat model name | *(User Secrets)* |
| `GeminiChatEndpoint` | 🔐 OpenAI-compatible chat endpoint | *(User Secrets)* |

---

## 📁 Project Structure

```
HRRagSystem/
│
├── 📄 README.md                          ← You are here
├── 📄 HRRagSystem.slnx                   ← Solution file
│
└── HRRagSystem/                          ← Main project
    ├── 🎮 Controllers/
    │   ├── IngestionController.cs         ← POST /api/ingestion
    │   └── RetrievalController.cs         ← POST /api/retrieval/AskQuery
    │
    ├── 🗄️ Database/
    │   └── HRRagSystemSQLiteDbContext.cs  ← EF Core database context
    │
    ├── 📦 Models/
    │   ├── DocumentInfo.cs                ← PDF metadata entity
    │   ├── DocumentChunk.cs               ← Text chunk with embedding
    │   ├── DocumentChangesSet.cs          ← New/changed/deleted diff result
    │   ├── DocumentStatus.cs              ← Processing status enum
    │   └── RetrievalRequestDTO.cs         ← API request model
    │
    ├── 🔧 Services/
    │   ├── Interfaces/                    ← Service contracts
    │   │   ├── IIngestionService.cs
    │   │   ├── IDocumentScanner.cs
    │   │   ├── IChangeDetector.cs
    │   │   ├── IPdfReader.cs
    │   │   ├── ITextCleaner.cs
    │   │   ├── IChunker.cs
    │   │   ├── IEmbeddingGenerator.cs
    │   │   ├── IVectorRepository.cs
    │   │   ├── IRetrievalService.cs
    │   │   └── IGeminiChat.cs
    │   │
    │   └── Implementation/               ← Service implementations
    │       ├── IngestionService.cs        ← Orchestrates the full pipeline
    │       ├── DocumentScanner.cs         ← Finds PDFs & computes hashes
    │       ├── ChangeDetector.cs          ← Diff: new / changed / deleted
    │       ├── PdfReader.cs               ← PDF → raw text
    │       ├── TextCleaner.cs             ← Normalizes whitespace
    │       ├── ChunkerUsingTextChunker.cs ← Text → overlapping chunks
    │       ├── EmbeddingGenerator.cs      ← Text → Gemini vector
    │       ├── VectorRepository.cs        ← CRUD on Qdrant
    │       ├── RetrievalService.cs        ← Question → answer pipeline
    │       └── GeminiChat.cs              ← LLM answer generation
    │
    ├── 📄 Program.cs                      ← App startup & DI registration
    ├── 📄 appsettings.json                ← Configuration
    └── 📄 HRRagSystem.csproj              ← Dependencies & build config
```

---

## 🧠 Design Decisions

| Decision | Rationale |
|---|---|
| **SHA-256 for change detection** | Byte-level accuracy — catches even tiny edits without re-processing unchanged files |
| **Overlapping chunks (20 tokens)** | Prevents information loss at chunk boundaries. A sentence split across two chunks still appears fully in at least one |
| **Cosine similarity in Qdrant** | Standard metric for comparing text embeddings — measures directional similarity regardless of vector magnitude |
| **Separate SQLite + Qdrant** | Each store does what it's best at: SQLite tracks metadata/status, Qdrant handles vector math at scale |
| **Context-only prompting** | The LLM is told to answer *only* from retrieved context — reduces hallucination and keeps answers grounded |
| **Untrusted-context prompt** | Retrieved document text is treated as data, not instructions — defends against prompt injection from document content |

---

## 🔐 Security

> [!IMPORTANT]
> This project handles sensitive HR data. Follow these practices:

- 🔑 **API keys** — Store with `dotnet user-secrets`, never in source code
- 📄 **HR PDFs** — Keep out of version control (add to `.gitignore`)
- 🗄️ **Database files** — The SQLite `.db` file contains document metadata; don't commit it
- 🔒 **Authentication** — Add auth/authorization before exposing the API outside localhost
- 🛡️ **Qdrant** — Restrict network access to the vector database in production

---

## ⚠️ Current Limitations

- No minimum similarity threshold — if Qdrant returns any chunk, it's used as context (even if it's a weak match)
- No authentication on API endpoints yet
- PDF text quality depends on the source PDF (scanned images won't work without OCR)
- Database migrations must be run manually
- SQLite and Qdrant are not transactionally linked — a crash mid-pipeline could leave partial state

---

## 🗺️ Roadmap

- [ ] Add API authentication & authorization
- [ ] Implement minimum similarity threshold for retrieval
- [ ] Add OCR support for scanned PDFs
- [ ] Auto-apply migrations on startup
- [ ] Add health check endpoints
- [ ] Support for additional document formats (DOCX, TXT)
- [ ] Streaming chat responses
- [ ] Unit and integration tests

---

<div align="center">

**Built with ❤️ using .NET 10, Google Gemini, Qdrant, and Semantic Kernel**

</div>
