using System;
using UnityEngine;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Default resolver: the first active component of the command's type in any loaded scene.
    /// </summary>
    public sealed class SceneComponentResolver : ITargetResolver {
        public bool TryResolve(Type type, out object target) {
            target = null;
            if (!typeof(Component).IsAssignableFrom(type)) return false;

            var found = UnityEngine.Object.FindAnyObjectByType(type, FindObjectsInactive.Exclude);
            if (found == null) return false;

            target = found;
            return true;
        }
    }
}
