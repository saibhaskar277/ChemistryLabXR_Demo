using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Runs callbacks from background / Java / native threads on Unity's main thread.</summary>
public class MainThreadDispatcher : MonoBehaviour
{
    static MainThreadDispatcher instance;
    static readonly Queue<Action> queue = new Queue<Action>();

    /// <summary>Call once from the main thread (Speech does this in Awake).</summary>
    public static MainThreadDispatcher Ensure()
    {
        if (instance == null)
        {
            var go = new GameObject("MainThreadDispatcher");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MainThreadDispatcher>();
        }
        return instance;
    }

    public static void Run(Action a)
    {
        if (a == null) return;
        lock (queue) queue.Enqueue(a);
    }

    public static Coroutine StartRoutine(IEnumerator r) => Ensure().StartCoroutine(r);

    void Update()
    {
        while (true)
        {
            Action a;
            lock (queue) { if (queue.Count == 0) break; a = queue.Dequeue(); }
            try { a(); } catch (Exception e) { Debug.LogException(e); }
        }
    }
}
