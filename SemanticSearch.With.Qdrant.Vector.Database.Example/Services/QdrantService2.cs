using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel.Connectors.Qdrant;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace SemanticSearch.With.Qdrant.Vector.Database.Example.Services
{
    public class QdrantService2<T> where T : class
    {
        readonly QdrantClient _qdrantClient;
        readonly QdrantVectorStore _qdrantVectorStore;
        public QdrantService2(EmbeddingService embeddingService, IConfiguration configuration)
        {
            IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator = embeddingService.EmbeddingGenerator;

            _qdrantClient = new QdrantClient(configuration["Qdrant:Host"], int.Parse(configuration["Qdrant:Port"]));
            _qdrantVectorStore = new QdrantVectorStore(
                qdrantClient: _qdrantClient,
                ownsClient: true,
                options: new QdrantVectorStoreOptions
                {
                    EmbeddingGenerator = embeddingGenerator
                });
        }

        public QdrantClient QdrantClient => _qdrantClient;
        public QdrantVectorStore QdrantVectorStore => _qdrantVectorStore;

        public async Task<QdrantCollection<Guid, T>> GetCollectionAsync(string collectionName)
        {
            var collection = _qdrantVectorStore.GetCollection<Guid, T>(collectionName);
            await collection.EnsureCollectionExistsAsync();
            return collection;
        }

        public async Task UpsertAsync(string collectionName, List<T> record)
        {
            var collection = await GetCollectionAsync(collectionName);
            await collection.UpsertAsync(record);
        }

        public async Task<IAsyncEnumerable<VectorSearchResult<T>>> SearchAsync(string collectionName, string searchValue, int? top = 5, VectorSearchOptions<T>? vectorSearchOptions = null)
        {
            var collection = await GetCollectionAsync(collectionName);
            return collection.SearchAsync(searchValue, top: top ?? 5, options: vectorSearchOptions);
        }

        public async Task<ScrollResponse> GetVectorDatasFromCollectionAsync(string collectionName, uint? limit = 5)
        {
            var scrollResponse = await _qdrantClient.ScrollAsync(
                    collectionName: collectionName,
                    limit: limit ?? 5,
                    offset: null,
                    vectorsSelector: new WithVectorsSelector
                    {
                        Enable = true
                    });

            return scrollResponse;
        }
    }
}
