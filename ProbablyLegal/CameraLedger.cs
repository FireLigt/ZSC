using System.Collections.Generic;
namespace ProbablyLegal {
    public sealed class CameraLedger {
        private readonly HashSet<PumpCase> pending = new HashSet<PumpCase>();
        public int Battery { get; private set; } = 100;
        public int Capacity { get; private set; } = 1;
        public int Components { get; private set; } = 2;
        public int Pending { get { return pending.Count; } }
        public bool Start() { if (Battery < 20) return false; Battery -= 20; return true; }
        public bool Upgrade() { if (Components <= 0) return false; Components--; Capacity++; return true; }
        public bool Capture(PumpCase customer) { if (pending.Contains(customer)) return true; if (pending.Count >= Capacity) return false; pending.Add(customer); return true; }
        public int SubmitBatch() { int n = pending.Count; pending.Clear(); return n; }
    }
}
