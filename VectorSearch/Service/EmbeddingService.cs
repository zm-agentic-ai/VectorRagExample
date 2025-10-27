using System;
using System.Linq;
using System.Threading.Tasks;
using OpenAI;
using OpenAI.Embeddings;
using VectorSearch.Interface;

namespace VectorSearch.Service
{
    public class EmbeddingService : IEmbeddingService
    {
        private readonly OpenAIClient _client;
        private readonly string openaiKey;
        public EmbeddingService(string apiKey)
        {
            openaiKey = apiKey;
        }

        public async Task<List<float>> CreateEmbeddingAsync(string text)
        {
            EmbeddingClient embeddingClient = new EmbeddingClient(
              model: "text-embedding-3-small",
              apiKey: openaiKey
             );

            var response = await embeddingClient.GenerateEmbeddingAsync(text);

            return response.Value.ToFloats().ToArray().ToList();
        }
    }
}
