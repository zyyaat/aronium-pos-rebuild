using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Pos.Core.Mvvm
{
    /// <summary>Minimal INotifyPropertyChanged base, the same role as Aronium.ViewModelBase.</summary>
    public abstract class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void RaisePropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;
            field = value;
            RaisePropertyChanged(name);
            return true;
        }
    }

    /// <summary>Simple parameterless / parameterized command, the role of Aronium.Command.</summary>
    public class RelayCommand : ICommand
    {
        private static readonly List<WeakReference> LiveCommands = new List<WeakReference>();

        private readonly Action<object> _execute;
        private readonly Predicate<object> _canExecute;

        public RelayCommand(Action<object> execute, Predicate<object> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
            LiveCommands.Add(new WeakReference(this));
        }

        public RelayCommand(Action execute, Func<bool> canExecute = null)
            : this(_ => execute(), canExecute == null ? (Predicate<object>)null : _ => canExecute())
        {
        }

        public event EventHandler CanExecuteChanged;

        /// <summary>RaiseCanExecute replaces the WPF command manager so Core stays UI-free.</summary>
        public void RaiseCanExecute()
        {
            EventHandler handler = CanExecuteChanged;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute(parameter);

        public void Execute(object parameter) => _execute(parameter);

        /// <summary>
        /// Re-queries CanExecuteChanged on every live command — the CommandManager replacement
        /// that keeps Core free of WPF assemblies.
        /// </summary>
        public static void Refresh()
        {
            lock (LiveCommands)
            {
                for (int i = LiveCommands.Count - 1; i >= 0; i--)
                {
                    var command = LiveCommands[i].Target as RelayCommand;
                    if (command == null)
                    {
                        LiveCommands.RemoveAt(i);
                        continue;
                    }
                    command.RaiseCanExecute();
                }
            }
        }
    }

    /// <summary>Typed command parameter.</summary>
    public class RelayCommand<T> : RelayCommand
    {
        public RelayCommand(Action<T> execute, Predicate<T> canExecute = null)
            : base(obj => execute(Cast(obj)), obj => canExecute == null || canExecute(Cast(obj)))
        {
        }

        private static T Cast(object parameter)
        {
            return (T)parameter;
        }
    }
}
