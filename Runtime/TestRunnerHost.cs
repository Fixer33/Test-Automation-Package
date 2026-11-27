using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Fixer33.TestAutomation
{
    /// <summary>Hidden object that runs live routines and smoke runs.</summary>
    [AddComponentMenu("")]
    internal sealed class TestRunnerHost : MonoBehaviour
    {
        private static TestRunnerHost _instance;

        public static TestRunnerHost Instance
        {
            get
            {
                if (!_instance)
                {
                    var go = new GameObject("[TestAutomation]") { hideFlags = HideFlags.HideInHierarchy };
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<TestRunnerHost>();
                }
                return _instance;
            }
        }

        /// <summary>
        /// Runs a routine (including nested IEnumerators) and reports the first exception's message,
        /// or null on success, through <paramref name="done"/>.
        /// </summary>
        public static IEnumerator Guarded(IEnumerator routine, Action<string> done)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            while (stack.Count > 0)
            {
                bool moved;
                object current;
                try
                {
                    moved = stack.Peek().MoveNext();
                    current = moved ? stack.Peek().Current : null;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    done?.Invoke(e.Message);
                    yield break;
                }

                if (!moved)
                {
                    stack.Pop();
                    continue;
                }

                if (current is IEnumerator nested)
                {
                    stack.Push(nested);
                    continue;
                }

                yield return current;
            }
            done?.Invoke(null);
        }
    }
}
