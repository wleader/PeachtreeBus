using PeachtreeBus.Data;

namespace PeachtreeBus.Sagas
{
    /// <summary>
    /// Represents a row in the saga data table.
    /// </summary>
    public class SagaData
    {
        /// <summary>
        /// Primary key, Identity
        /// </summary>
        public virtual Identity Id { get; set; }

        /// <summary>
        /// A Unique ID. Maybe redundant, but good for logging.
        /// </summary>
        public virtual required UniqueIdentity SagaId { get; init; }

        /// <summary>
        /// What instance of the Saga class is the data related to.
        /// </summary>
        public virtual required SagaKey Key { get; init; }

        /// <summary>
        /// The serialized Saga Data.
        /// </summary>
        public virtual required SerializedData Data { get; set; }

        /// <summary>
        /// Supplementary information about the saga.
        /// </summary>
        public virtual required Convertable<SagaMetaData> MetaData { get; set; }

        public virtual required bool Blocked { get; set; }
    }

    public readonly record struct SagaMetaData(
        UtcDateTime Started,
        UtcDateTime LastMessageTime);
}
