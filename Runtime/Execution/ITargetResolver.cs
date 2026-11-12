using System;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Finds the object an instance command runs on. Projects add resolvers for objects that
    /// a scene search can't find, such as services.
    /// </summary>
    public interface ITargetResolver {
        bool TryResolve(Type type, out object target);
    }
}
