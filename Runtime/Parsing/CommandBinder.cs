using System;
using System.Collections.Generic;
using System.Linq;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Matches argument tokens to a command's parameters, filling defaults and params arrays.
    /// </summary>
    public static class CommandBinder {
        public static object[] Bind(CommandInfo command, IReadOnlyList<CommandToken> arguments) {
            var parameters = command.Parameters;
            var fixedCount = command.HasParamsArray ? parameters.Length - 1 : parameters.Length;
            if (!command.HasParamsArray && arguments.Count > fixedCount) {
                throw Error(command, $"Too many arguments: expected at most {fixedCount}, got {arguments.Count}.");
            }

            var values = new object[parameters.Length];
            for (var i = 0; i < fixedCount; i++) {
                var parameter = parameters[i];
                if (i < arguments.Count) {
                    values[i] = ParseArgument(command, parameter.Name, arguments[i], parameter.ParameterType);
                } else if (parameter.HasDefaultValue) {
                    values[i] = parameter.DefaultValue;
                } else {
                    throw Error(command, $"Missing argument '{parameter.Name}'.");
                }
            }

            if (command.HasParamsArray) {
                var parameter = parameters[^1];
                var elementType = parameter.ParameterType.GetElementType();
                var rest = arguments.Skip(fixedCount).ToList();
                try {
                    // A single [..] group fills the params array directly; otherwise each loose token is one element.
                    values[^1] = rest.Count == 1 && rest[0].IsBracketGroup && rest[0].Text[0] == '['
                        ? ArgumentParser.Parse(rest[0], parameter.ParameterType)
                        : ArgumentParser.ParseArray(rest, elementType);
                } catch (CommandInputException e) {
                    throw Error(command, $"Argument '{parameter.Name}': {e.Message}");
                }
            }

            return values;
        }

        private static object ParseArgument(CommandInfo command, string name, CommandToken token, Type type) {
            try {
                return ArgumentParser.Parse(token, type);
            } catch (CommandInputException e) {
                throw Error(command, $"Argument '{name}': {e.Message}");
            }
        }

        private static CommandInputException Error(CommandInfo command, string message) {
            return new CommandInputException($"{message}\nUsage: {command.Usage}");
        }
    }
}
