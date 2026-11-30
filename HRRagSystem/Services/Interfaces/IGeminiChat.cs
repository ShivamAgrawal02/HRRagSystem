using Qdrant.Client.Grpc;

namespace HRRagSystem.Services.Interfaces
{
    public interface IGeminiChat
    {
        public Task<string> getAnswerFromModel(IReadOnlyList<ScoredPoint> context, string userQuery);
    }
}
