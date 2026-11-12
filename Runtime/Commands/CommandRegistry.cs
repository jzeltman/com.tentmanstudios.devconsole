using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// All [Command] methods, looked up by name (case-insensitive).
    /// </summary>
    public sealed class CommandRegistry {
        private const BindingFlags MethodFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        private readonly List<CommandInfo> commands;
        private readonly Dictionary<string, CommandInfo> byName;

        public IReadOnlyList<CommandInfo> Commands => commands;

        private CommandRegistry(List<CommandInfo> commands) {
            this.commands = commands;
            byName = commands.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
        }

        public bool TryGet(string name, out CommandInfo command) {
            if (string.IsNullOrEmpty(name)) {
                command = null;
                return false;
            }

            return byName.TryGetValue(name, out command);
        }

        /// <summary>
        /// Scans the assemblies that can declare commands: those that reference the attribute assembly.
        /// Test assemblies are skipped so their fixture commands never reach the real console.
        /// </summary>
        public static CommandRegistry Discover() {
            return FromAssemblies(AppDomain.CurrentDomain.GetAssemblies().Where(CanDeclareCommands));
        }

        public static CommandRegistry FromAssemblies(IEnumerable<Assembly> assemblies) {
            var types = new List<Type>();
            foreach (var assembly in assemblies) {
                types.AddRange(GetLoadableTypes(assembly));
            }

            return FromTypes(types);
        }

        public static CommandRegistry FromTypes(IEnumerable<Type> types) {
            var found = new List<CommandInfo>();
            var problems = new List<string>();

            foreach (var type in types) {
                if (type == null) continue;
                foreach (var method in type.GetMethods(MethodFlags)) {
                    var attributes = method.GetCustomAttributes<CommandAttribute>(false).ToArray();
                    if (attributes.Length == 0) continue;

                    var methodProblems = Validate(method);
                    if (methodProblems.Count > 0) {
                        problems.AddRange(methodProblems.Select(p => $"{type.FullName}.{method.Name}: {p}"));
                        continue;
                    }

                    foreach (var attribute in attributes) {
                        var name = string.IsNullOrWhiteSpace(attribute.Name) ? method.Name : attribute.Name.Trim();
                        if (!CommandInfo.IsValidName(name)) {
                            problems.Add($"{type.FullName}.{method.Name}: command name '{name}' must not contain spaces or quotes.");
                            continue;
                        }

                        found.Add(new CommandInfo(name, attribute.Description, method));
                    }
                }
            }

            foreach (var duplicate in found.GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1)) {
                problems.Add($"command '{duplicate.Key}' is declared more than once: {string.Join(", ", duplicate.Select(c => c.Location))}.");
            }

            if (problems.Count > 0) throw new CommandDefinitionException(problems);

            found.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return new CommandRegistry(found);
        }

        private static List<string> Validate(MethodInfo method) {
            var problems = new List<string>();
            if (method.IsGenericMethodDefinition) problems.Add("generic methods can't be commands.");
            if (method.DeclaringType != null && method.DeclaringType.ContainsGenericParameters) problems.Add("methods on open generic types can't be commands.");

            var parameters = method.GetParameters();
            for (var i = 0; i < parameters.Length; i++) {
                var parameter = parameters[i];
                if (parameter.ParameterType.IsByRef) {
                    problems.Add($"parameter '{parameter.Name}' is ref/out, which commands can't fill.");
                    continue;
                }

                var isParams = i == parameters.Length - 1 && parameter.IsDefined(typeof(ParamArrayAttribute), false);
                var type = isParams ? parameter.ParameterType.GetElementType() : parameter.ParameterType;
                if (!ArgumentParser.CanParse(type)) {
                    problems.Add($"parameter '{parameter.Name}' has unsupported type {TypeNames.Friendly(parameter.ParameterType)}.");
                }

                var suggest = parameter.GetCustomAttribute<SuggestAttribute>();
                if (suggest != null) {
                    var source = suggest.SourceType;
                    if (!typeof(ISuggestionSource).IsAssignableFrom(source)) {
                        problems.Add($"parameter '{parameter.Name}' suggests from {source.Name}, which doesn't implement ISuggestionSource.");
                    } else if (source.IsAbstract || source.GetConstructor(Type.EmptyTypes) == null) {
                        problems.Add($"parameter '{parameter.Name}' suggests from {source.Name}, which needs a public parameterless constructor.");
                    }
                }
            }

            return problems;
        }

        private static bool CanDeclareCommands(Assembly assembly) {
            if (assembly.IsDynamic) return false;
            var attributeAssembly = typeof(CommandAttribute).Assembly.GetName().Name;
            if (assembly.GetName().Name == attributeAssembly) return false;

            var references = assembly.GetReferencedAssemblies();
            return references.Any(r => r.Name == attributeAssembly) && references.All(r => r.Name != "nunit.framework");
        }

        private static IEnumerable<Type> GetLoadableTypes(Assembly assembly) {
            try {
                return assembly.GetTypes();
            } catch (ReflectionTypeLoadException e) {
                return e.Types.Where(t => t != null);
            }
        }
    }
}
