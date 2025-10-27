using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.Json;
using System.Threading.Tasks;
using VectorSearch.Interface;
using VectorSearch.Models;
using VectorSearch.Service;
namespace VectorSearch.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ContentController : ControllerBase
    {
        private readonly IMongoCollection<BsonDocument> _collection;
        private readonly IEmbeddingService _embeddingService;
        private OpenAiService _openAiService;
        public ContentController(
            IMongoClient mongoClient,
            IEmbeddingService embeddingService)
        {
            var database = mongoClient.GetDatabase("VectorDB");
            _collection = database.GetCollection<BsonDocument>("Content");
            _embeddingService = embeddingService;
        }


        [HttpPost("upload")]
        public async Task<IActionResult> UploadContent([FromBody] DocumentDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Content))
                return BadRequest("Content is required.");

            // 1 - Generate Embedding Vector
            var vector = await _embeddingService.CreateEmbeddingAsync(request.Content);

            // 2 - Create MongoDB Document
            var document = new BsonDocument
                {
                    { "text", request.Content },
                    { "embedding", new BsonArray(vector) }
                };

            await _collection.InsertOneAsync(document);

            return Ok(new { message = "Content stored successfully", id = document["_id"].ToString() });
        }


        [HttpPost("search")]
        public async Task<IActionResult> SearchContent([FromBody] SearchRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Query))
                return BadRequest("Query is required.");

            // 1 - Embed the query using your embedding service
            var queryVector = await _embeddingService.CreateEmbeddingAsync(request.Query);

            // 2 - Vector search pipeline using $vectorSearch
            var pipeline = new[]
            {
                new BsonDocument("$vectorSearch", new BsonDocument
                {
                    { "index", "vector_index" },           // Your vector index name
                    { "queryVector", new BsonArray(queryVector) },
                    { "path", "embedding" },               // Field storing vectors
                    { "numCandidates", 100 },              // Number of candidates to search
                    { "limit", request.TopK }              // Top K results
                }),
                new BsonDocument("$project", new BsonDocument
                     {
                         { "text", 1 },
                         { "_id", 0 },
                         { "score", new BsonDocument("$meta", "vectorSearchScore") }
                     })

             };

            // 3 - Execute the aggregation
            var cursor = await _collection.AggregateAsync<BsonDocument>(pipeline);

            var documents = await cursor.ToListAsync();

            if (!documents.Any())
                return NotFound("No relevant content found.");

            // 4 - Combine retrieved texts as context with checking score above 0.8
            string context = string.Join("\n", documents
            .Where(d => d.Contains("score") && d["score"].ToDouble() > 0.8)
            .Select(d => d["text"].AsString));
            
            if (string.IsNullOrWhiteSpace(context))
                return NotFound("No relevant content found.");
            
            // 5 - Use LLM to refine answer
            var prompt = $@"
            You are a helpful assistant. Use the following context to answer the question.

            Context: {context}
            Question: {request.Query}

            Answer:";

            _openAiService = new OpenAiService();
            var refinedAnswer = await _openAiService.GenerateResponseAsync(prompt);
            using var doc = JsonDocument.Parse(refinedAnswer);
            var message = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return Ok(new { Answer = message });
        }


    }
}

