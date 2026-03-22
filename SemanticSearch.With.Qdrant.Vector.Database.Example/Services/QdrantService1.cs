using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace SemanticSearch.With.Qdrant.Vector.Database.Example.Services
{
    public class QdrantService1
    {
        readonly QdrantClient _qdrantClient;
        public QdrantService1(IConfiguration configuration)
            => _qdrantClient = new QdrantClient(configuration["Qdrant:Host"], int.Parse(configuration["Qdrant:Port"]));

        public QdrantClient QdrantClient => _qdrantClient;

        public async Task CreateCollectionAsync(string collectionName)
        {
            var hasCollection = await _qdrantClient.CollectionExistsAsync(collectionName);

            if (!hasCollection)
                await _qdrantClient.CreateCollectionAsync(collectionName, new VectorParams
                {
                    Size = 1536, //Bu collection içerisinde her vector'ün kaç boyutlu olacağını belirtir. Örneğin, 1536 boyutlu bir vector kullanıyorsanız, bu değeri 1536 olarak ayarlamalısınız.
                    Distance = Distance.Cosine
                });
        }

        public async Task UpsertAsync(string collectionName, List<PointStruct> points)
            => await _qdrantClient.UpsertAsync(collectionName, points);

        public async Task<IReadOnlyList<ScoredPoint>> SearchAsync(string collectionName, ReadOnlyMemory<float> queryEmbedding, ulong? limit = 5, Filter? filter = null)
            => await _qdrantClient.SearchAsync(collectionName, queryEmbedding, limit: limit ?? 5, filter: filter);

        public async Task<ScrollResponse> GetVectorDatasFromCollectionAsync(string collectionName, uint? limit = 5, bool? vector = false)
        {
            var scrollResponse = await _qdrantClient.ScrollAsync(
                     collectionName: collectionName,
                     limit: limit ?? 5,
                     offset: null,
                     vectorsSelector: new WithVectorsSelector
                     {
                         Enable = vector ?? false
                     });

            return scrollResponse;
        }
    }
}
