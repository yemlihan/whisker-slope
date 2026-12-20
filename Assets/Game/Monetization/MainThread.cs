using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhiskerSlope.Monetization
{
    /// Marshals callbacks from SDK threads (ad/IAP plugins) to the main thread.
    public sealed class MainThread : MonoBehaviour
    {
        private static MainThread _inst;
        private static readonly object Lock = new object();
        private static readonly Queue<Action> Queue = new Queue<Action>();

        private void Awake() { _inst = this; }
        private void OnDestroy() { if (_inst == this) _inst = null; }

        public static void Post(Action a)
        {
            if (a == null) return;
            if (_inst == null) { a(); return; }   // no dispatcher: run inline
            lock (Lock) { Queue.Enqueue(a); }
        }

        private void Update()
        {
            while (true)
            {
                Action a = null;
                lock (Lock) { if (Queue.Count > 0) a = Queue.Dequeue(); }
                if (a == null) break;
                try { a(); } catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
