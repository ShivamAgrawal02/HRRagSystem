using HRRagSystem.Models;
using HRRagSystem.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SQLitePCL;
using System.Runtime.InteropServices;

namespace HRRagSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RetrievalController : ControllerBase
    {
        private readonly IRetrievalService _retrievalService;
        public RetrievalController(IRetrievalService retrievalService)
        {
            _retrievalService = retrievalService;
        }
        [HttpPost("AskQuery")]
        public async Task<string> AskQueryAsync(RetrievalRequestDTO request, CancellationToken cancellationToken)
        {
            if(!ModelState.IsValid)
            {
                return  "Invalid Query";
            }
            return await _retrievalService.processQueryAsync(request.UserQuery, cancellationToken);

          
        }
    }
}
