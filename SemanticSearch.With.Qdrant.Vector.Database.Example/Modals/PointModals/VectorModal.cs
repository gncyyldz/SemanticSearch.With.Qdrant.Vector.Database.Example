using Microsoft.Extensions.VectorData;

namespace SemanticSearch.With.Qdrant.Vector.Database.Example.Modals.PointModals
{
    public class VectorModel
    {
        [VectorStoreKey]
        public Guid Id { get; set; }
        [VectorStoreData]
        public string Text { get; set; }

        [VectorStoreData(IsIndexed = true)]
        public string Category { get; set; }

        [VectorStoreVector(1536)]
        public float[] Vectors { get; set; }
    }
}
