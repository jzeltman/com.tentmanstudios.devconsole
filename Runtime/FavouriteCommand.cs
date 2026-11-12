using System;
using UnityEngine;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// A one-click button on the favourites strip.
    /// </summary>
    [Serializable]
    public sealed class FavouriteCommand {
        [SerializeField] private string label;
        [SerializeField] private string command;

        public string Label => label;
        public string Command => command;

        public FavouriteCommand(string label, string command) {
            this.label = label;
            this.command = command;
        }
    }
}
