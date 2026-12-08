using UnityEngine;

namespace ProbablyLegal
{
    public sealed class ModEntry : IMod
    {
        private ModLog log;
        private GameObject counter;

        public void Init(ModManifest manifest)
        {
            log = new ModLog(manifest);
        }

        public void OnEnable()
        {
            if (counter != null) return;
            counter = new GameObject("ProbablyLegal.Counter");
            Object.DontDestroyOnLoad(counter);
            counter.AddComponent<JudicialBridge>();
            counter.AddComponent<CounterUI>();
            log.Log("Legal counter enabled.");
        }

        public void OnDisable()
        {
            if (counter != null) Object.Destroy(counter);
            counter = null;
        }
    }
}

