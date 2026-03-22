using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Embeddings;

namespace SemanticSearch.With.Qdrant.Vector.Database.Example.Services
{
    public class EmbeddingService
    {
        private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddingGenerator;
        public IEmbeddingGenerator<string, Embedding<float>> EmbeddingGenerator => _embeddingGenerator;

        public EmbeddingService(IConfiguration configuration)
        {
            var embeddingClient = new EmbeddingClient(
                model: configuration["OpenRouter:Model"],
                credential: new System.ClientModel.ApiKeyCredential(key: configuration["OpenRouter:Key"]!),
                options: new OpenAIClientOptions
                {
                    Endpoint = new Uri(configuration["OpenRouter:Endpoint"]!)
                }
                );

            _embeddingGenerator = embeddingClient.AsIEmbeddingGenerator();
        }

        // Tek bir metni embedding eden metottur.
        public async Task<float[]> GenerateEmbeddingAsync(string text)
        {
            var result = await EmbeddingGenerator.GenerateAsync(text);

            return result.Vector.ToArray();
        }

        //Daha hızlı bir embedding işlemi sağlayan metottur.
        public async Task<ReadOnlyMemory<float>> GenerateVectorAsync(string text)
        {
            return await EmbeddingGenerator.GenerateVectorAsync(text);
        }

        public async Task<List<float[]>> GenerateEmbeddingsAsync(IEnumerable<string> texts)
        {
            var results = await EmbeddingGenerator.GenerateAsync(texts);
            return results
                .Select(embedding => embedding.Vector.ToArray())
                .ToList();
        }

        //İki vektör arasındaki cosine similarity'i hesaplar.
        //Değer -1 ile 1 arasında olacaktır. 1 = tatamen benzer, 0 = ilişkisiz, -1 = zıt
        public double CalculateCosineSimilarity(float[] vectors1, float[] vectors2)
        {
            //Vektör boyutları eşit olmalı
            if (vectors1.Length != vectors2.Length)
                throw new ArgumentException("Vektör boyutları eşleşmiyor!");

            //Dot product : İki vektörün nokta çarpımı
            //Σ(a[i] * b[i])
            double dotProduct = 0;

            //Magnitude (büyüklük) hesaplamaları
            // ||a|| = √(Σ(a[i]²))
            double mag1 = 0, mag2 = 0;

            //Tüm boyutlar için hesaplama
            for (int i = 0; i < vectors1.Length; i++)
            {
                dotProduct += vectors1[i] * vectors2[i]; // a[i] * b[i]
                mag1 += vectors1[i] * vectors1[i];      // a[i]²
                mag2 += vectors2[i] * vectors2[i];      // b[i]²
            }

            //Magnitude'ların karakökünü alma
            mag1 = Math.Sqrt(mag1);
            mag2 = Math.Sqrt(mag2);

            //Sıfır vektör kontrolü
            if (mag1 == 0 || mag2 == 0)
                return 0;

            //Cosine similarity formülü: (a · b) / (||a|| * ||b||)
            return dotProduct / (mag1 * mag2);
        }
    }
}
