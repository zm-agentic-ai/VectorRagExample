using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace VectorSearch.Models
{
    public class DocumentDto
    {
        public string Content { get; set; }
    }

    public class SearchRequest
    {
        public string Query { get; set; }
        public int TopK { get; set; } = 5;
    }

}
