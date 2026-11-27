using System.Collections.Generic;
using Fixer33.InputManager;
using UnityEngine;

namespace Fixer33.TestAutomation
{
    /// <summary>Default driver: injects actions into com.fixer33.input-manager (GameInput.Virtual).</summary>
    public sealed class GameInputDriver : IInputDriver
    {
        private readonly HashSet<string> _buttons = new();
        private readonly HashSet<string> _vectors = new();

        public void SetButton(string action, bool pressed)
        {
            GameInput.Virtual.SetButton(action, pressed);
            if (pressed) _buttons.Add(action);
            else _buttons.Remove(action);
        }

        public void SetVector(string action, Vector2 value)
        {
            GameInput.Virtual.SetVector(action, value);
            _vectors.Add(action);
        }

        public void ReleaseAll()
        {
            foreach (var action in _buttons) GameInput.Virtual.SetButton(action, false);
            foreach (var action in _vectors) GameInput.Virtual.SetVector(action, Vector2.zero);
            _buttons.Clear();
            _vectors.Clear();
        }
    }
}
