using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.VectorData;
using Qdrant.Client.Grpc;
using SemanticSearch.With.Qdrant.Vector.Database.Example.Modals.PointModals;
using SemanticSearch.With.Qdrant.Vector.Database.Example.Modals.Requests;
using SemanticSearch.With.Qdrant.Vector.Database.Example.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<QdrantService1>();
builder.Services.AddSingleton(typeof(QdrantService2<>));
builder.Services.AddSingleton<EmbeddingService>();

var app = builder.Build();

app.MapPost("/bulk-insert-example-data", async (EmbeddingService embeddingService, QdrantService1 qdrantService1, QdrantService2<VectorModel> qdrantService2, [FromQuery] char q = '1') =>
{
    if (q == '1')
    {
        await qdrantService1.CreateCollectionAsync("exampleCollection");

        Dictionary<string, string[]> documents = new Dictionary<string, string[]>
        {
            ["teknoloji"] = [
                "Yapay zekâ, modern yazılım geliştirmede devrim yaratıyor.",
                "Makine öğrenmesi uygulamaları her geçen gün daha yaygın hale geliyor.",
                "Bilgisayar algoritmaları veri analizi için vazgeçilmez bir araçtır.",
                "Yapay zekâ, makinelerin insan gibi düşünmesini sağlıyor."
                ],
            ["seyahat & doğa"] = [
                "Antalya, Türkiye’nin en popüler tatil bölgelerinden biridir.",
                "Ege kıyılarındaki plajlar yaz aylarında oldukça kalabalık olur.",
                "Kapadokya’daki balon turları turistlerin ilgisini çekiyor.",
                "Doğa yürüyüşleri ve kamp yapmak için Karadeniz yaylaları harikadır."
                ],
            ["sağlık & beslenme"] = [
                "Dengeli beslenme, sağlıklı bir yaşam için şarttır.",
                "Her gün yeterli su içmek vücudun fonksiyonlarını destekler.",
                "Protein ağırlıklı diyetler kas gelişimi için önemlidir.",
                "Yeterince uyumamak bağışıklık sistemini zayıflatabilir."
                ]
        };

        documents.ToList().ForEach(async document =>
        {
            IEnumerable<PointStruct> points = document.Value.Select(text =>
            {
                var embedding = embeddingService.GenerateEmbeddingAsync(text).Result;

                var pointStruct = new PointStruct
                {
                    Id = new PointId { Uuid = Guid.NewGuid().ToString() },
                    Payload =
                    {
                    ["text"] = text,
                    ["category"] = document.Key
                    },
                    Vectors = new Vectors(embedding.ToArray())
                };

                return pointStruct;
            });

            await qdrantService1.UpsertAsync("exampleCollection", points.ToList());
        });
    }
    else
    {
        await qdrantService2.GetCollectionAsync("exampleCollection");

        Dictionary<string, string[]> documents = new Dictionary<string, string[]>
        {
            ["alışveriş & ürün arama"] = [
                "Uygun fiyatlı bir dizüstü bilgisayar arıyorum.",
                "Bütçeme uygun laptop önerisi lazım.",
                "Ekonomik bir notebook satın almak istiyorum.",
                "Fiyat/performans açısından iyi bir bilgisayar arıyorum."
                ],
            ["yazılım & kodlama"] = [
                "C# ile web API geliştirmek istiyorum.",
                "ASP.NET kullanarak backend yazmayı öğreniyorum.",
                ".NET platformunda servis geliştirme üzerine çalışıyorum.",
                "Sunucu taraflı uygulama geliştirme ile ilgileniyorum.",
            ],
            ["eğitim & öğrenme"] = [
                "Yeni bir programlama dili öğrenmek istiyorum.",
                "Kod yazmayı sıfırdan nasıl öğrenebilirim?",
                "Yazılım geliştirmeye başlamak için kaynak arıyorum.",
                "Developer olmak için nereden başlamalıyım?"
                ]
        };

        documents.ToList().ForEach(async document =>
        {
            IEnumerable<VectorModel> points = document.Value.Select(text =>
            {
                var embedding = embeddingService.GenerateEmbeddingAsync(text).Result;

                var vectorModel = new VectorModel
                {
                    Id = Guid.NewGuid(),
                    Text = text,
                    Category = document.Key,
                    Vectors = embedding.ToArray()
                };

                return vectorModel;
            });

            await qdrantService2.UpsertAsync("exampleCollection", points.ToList());
        });
    }
});

app.MapGet("/get-datas", async (QdrantService1 qdrantService1, QdrantService2<VectorModel> qdrantService2, [FromQuery] char q = '1', [FromQuery] bool vector = false) =>
{
    if (q == '1')
    {
        var scrollResponse = await qdrantService1.GetVectorDatasFromCollectionAsync("exampleCollection", vector: vector);
        return Results.Ok(scrollResponse.Result.Select(point => new
        {
            point.Id.Uuid,
            Payload = point.Payload.Select(p => new
            {
                p.Key,
                p.Value.StringValue
            }),
            Vectors = point.Vectors is not null ? string.Join(",", point.Vectors.Vector.Dense.Data) : null
        }));
    }
    else
    {
        var scrollResponse = await qdrantService2.GetVectorDatasFromCollectionAsync("exampleCollection", 500);

        if (vector)
            return Results.Ok(scrollResponse.Result.Select(point => new
            {
                point.Id.Uuid,
                Payload = point.Payload.Select(p => new
                {
                    p.Key,
                    p.Value.StringValue
                }),
                Vectors = string.Join(",", point.Vectors.Vector.Dense.Data)
            }));

        return Results.Ok(scrollResponse.Result.Select(point => new
        {
            point.Id.Uuid,
            Payload = point.Payload.Select(p => new
            {
                p.Key,
                p.Value.StringValue
            })
        }));
    }
});

app.MapGet("/search/{text}", async (string text, QdrantService1 qdrantService1, QdrantService2<VectorModel> qdrantService2, EmbeddingService embeddingService, [FromQuery] char q = '1') =>
{
    if (q == '1')
    {
        var embedding = await embeddingService.GenerateVectorAsync(text);
        var scoredPoint = await qdrantService1.SearchAsync("exampleCollection", embedding);
        var results = scoredPoint
            .SelectMany(point => point.Payload,
                       (point, payload) => $"{payload.Key}: {payload.Value.StringValue}");
        return Results.Ok(results);
    }
    else
    {
        var scoredPoint = await qdrantService2.SearchAsync("exampleCollection", text);
        var results = scoredPoint
            .Where(point => point.Record.Category is not null && point.Record.Text is not null)
            .Select(point => $"Category: {point.Record.Category}\nText: {point.Record.Text}");

        #region Streaming
        //await foreach (var result in scoredPoint)
        //{
        //    Console.WriteLine($"Score: {result.Score}, Text: {result.Record.Text}");
        //}
        #endregion

        return Results.Ok(results);
    }
});

app.MapGet("/filtering-search/{text}", async (string text, QdrantService1 qdrantService1, QdrantService2<VectorModel> qdrantService2, EmbeddingService embeddingService, [FromQuery] char q = '1') =>
{
    if (q == '1')
    {
        var embedding = await embeddingService.GenerateVectorAsync(text);

        Filter filter = new Filter
        {
            Must =
            {
                new Condition
                {
                    Field = new FieldCondition
                    {
                        Key = "Category",
                        Match = new Match
                        {
                            Keyword = "alışveriş & ürün arama"
                        }
                    }
                }
            }
        };

        var scoredPoint = await qdrantService1.SearchAsync("exampleCollection", embedding, filter: filter);
        var results = scoredPoint
            .SelectMany(point => point.Payload,
                       (point, payload) => $"{payload.Key}: {payload.Value.StringValue}");
        return Results.Ok(results);
    }
    else
    {
        var vectorSearchOptions = new VectorSearchOptions<VectorModel>()
        {
            Filter = vectorModel => vectorModel.Category == "alışveriş & ürün arama"
        };

        var scoredPoint = await qdrantService2.SearchAsync("exampleCollection", text, vectorSearchOptions: vectorSearchOptions);
        var results = scoredPoint
            .Where(point => point.Record.Category is not null && point.Record.Text is not null)
            .Select(point => $"Category: {point.Record.Category}\nText: {point.Record.Text}");

        return Results.Ok(results);
    }
});

app.MapPost("/upsert", async (ValueUpsertRequest valueUpsertRequest, EmbeddingService embeddingService, QdrantService1 qdrantService1, QdrantService2<VectorModel> qdrantService2, [FromQuery] char q = '1') =>
{
    if (q == '1')
    {
        await qdrantService1.CreateCollectionAsync("exampleCollection");

        var embedding = await embeddingService.GenerateVectorAsync(valueUpsertRequest.Text);

        await qdrantService1.UpsertAsync("exampleCollection", [
                 new()
             {
                 Id = new PointId { Uuid = Guid.NewGuid().ToString() },
                 Vectors = new Vectors(embedding.ToArray()),
                 Payload =
                 {
                     ["text"] = valueUpsertRequest.Text,
                     ["category"] = valueUpsertRequest.Category
                 }
             }
             ]);
    }
    else
    {
        var embedding = await embeddingService.GenerateVectorAsync(valueUpsertRequest.Text);

        await qdrantService2.UpsertAsync("exampleCollection", [
                 new()
             {
                 Id = Guid.NewGuid(),
                 Vectors = embedding.ToArray(),
                 Text= valueUpsertRequest.Text,
                 Category = valueUpsertRequest.Category
             }
             ]);
    }
});

app.Run();
