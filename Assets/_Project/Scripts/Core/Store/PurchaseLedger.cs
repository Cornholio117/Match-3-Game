using System;
using System.Collections.Generic;

namespace Game.Core.Store
{
    /// <summary>
    /// The store transaction ids already delivered, so the same purchase is never delivered twice. It keeps the newest
    /// ones: a purchase the store still reports is always a recent one, and an unbounded list would grow with every pack bought.
    /// </summary>
    public sealed class PurchaseLedger
    {
        public const int DefaultCapacity = 100;

        private readonly int _capacity;
        private readonly Queue<string> _order = new Queue<string>();
        private readonly HashSet<string> _ids = new HashSet<string>();

        public PurchaseLedger(int capacity = DefaultCapacity)
        {
            if (capacity < 1)
                throw new ArgumentOutOfRangeException(nameof(capacity));

            _capacity = capacity;
        }

        public int Count => _ids.Count;

        public bool Contains(string transactionId)
        {
            return !string.IsNullOrEmpty(transactionId) && _ids.Contains(transactionId);
        }

        /// <summary>Remembers an id. An id already known, or an empty one, changes nothing. The oldest id is forgotten when the ledger is full.</summary>
        public void Record(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId) || !_ids.Add(transactionId))
                return;

            _order.Enqueue(transactionId);
            while (_order.Count > _capacity)
                _ids.Remove(_order.Dequeue());
        }

        /// <summary>The ids, oldest first.</summary>
        public string[] ToArray()
        {
            return _order.ToArray();
        }

        /// <summary>Replaces the ledger with saved ids (oldest first). A null list empties it.</summary>
        public void Restore(string[] transactionIds)
        {
            _order.Clear();
            _ids.Clear();

            if (transactionIds == null)
                return;

            for (var i = 0; i < transactionIds.Length; i++)
                Record(transactionIds[i]);
        }
    }
}
