using UnityEngine;

namespace Fixer33.TestAutomation
{
    /// <summary>Where TestApi sends simulated input.</summary>
    public interface IInputDriver
    {
        void SetButton(string action, bool pressed);
        void SetVector(string action, Vector2 value);
        void ReleaseAll();
    }
}
