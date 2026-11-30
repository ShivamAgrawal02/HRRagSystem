namespace HRRagSystem.Services.Interfaces
{
    public interface IRetrievalService
    {
        public Task<string> processQueryAsync(string userquery, CancellationToken cancellationToken = default);
    }
}
