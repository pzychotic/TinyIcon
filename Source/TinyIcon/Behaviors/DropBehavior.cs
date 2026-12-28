using Microsoft.Xaml.Behaviors;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using TinyIcon.Models;

namespace TinyIcon.Behaviors;

/// <summary>
/// Makes the associated element a file drop target and forwards a <see cref="FileDrop"/> to <see cref="Command"/>.
/// Which files are accepted is the command's business, not the behavior's.
/// </summary>
/// <remarks>
/// Targets can be nested: the innermost one handles the drop. An inner one sets <see cref="Target"/> to say
/// what was dropped on, and can be highlighted through <see cref="IsDropTargetProperty"/>.
/// </remarks>
public sealed class DropBehavior : Behavior<UIElement>
{
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command),
            typeof(ICommand),
            typeof(DropBehavior),
            new PropertyMetadata(null));

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Passed on as <see cref="FileDrop.Target"/>; null when the drop concerns the whole window.</summary>
    public static readonly DependencyProperty TargetProperty =
        DependencyProperty.Register(
            nameof(Target),
            typeof(object),
            typeof(DropBehavior),
            new PropertyMetadata(null));

    public object? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    private static readonly DependencyPropertyKey IsDropTargetPropertyKey =
        DependencyProperty.RegisterAttachedReadOnly(
            "IsDropTarget",
            typeof(bool),
            typeof(DropBehavior),
            new PropertyMetadata(false));

    /// <summary>
    /// True on the associated element while files that would go to its <see cref="Target"/> are dragged over it.
    /// </summary>
    public static readonly DependencyProperty IsDropTargetProperty = IsDropTargetPropertyKey.DependencyProperty;

    public static bool GetIsDropTarget(DependencyObject element) => (bool)element.GetValue(IsDropTargetProperty);

    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.AllowDrop = true;
        AssociatedObject.DragEnter += OnDragOver;
        // Children of the drop target reset the effect as the pointer moves over them, so keep setting it.
        AssociatedObject.DragOver += OnDragOver;
        AssociatedObject.DragLeave += OnDragLeave;
        AssociatedObject.Drop += OnDrop;
    }

    protected override void OnDetaching()
    {
        AssociatedObject.AllowDrop = false;
        AssociatedObject.DragEnter -= OnDragOver;
        AssociatedObject.DragOver -= OnDragOver;
        AssociatedObject.DragLeave -= OnDragLeave;
        AssociatedObject.Drop -= OnDrop;
        base.OnDetaching();
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;

        // An icon replaces everything, so highlighting a single target for it would mislead.
        SetIsDropTarget(Target is not null && ReadDrop(e) is { Path: not null, IsIcon: false });
        e.Handled = true;
    }

    private void OnDragLeave(object? sender, DragEventArgs e) => SetIsDropTarget(false);

    private void OnDrop(object? sender, DragEventArgs e)
    {
        SetIsDropTarget(false);
        if (Command is not { } command)
            return;

        // Deferred because the drag source (e.g. Explorer) is blocked until this handler returns, and the
        // command may show a dialog.
        if (ReadDrop(e) is { } drop)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                if (command.CanExecute(drop))
                    command.Execute(drop);
            });
        }

        e.Handled = true;
    }

    private FileDrop? ReadDrop(DragEventArgs e) =>
        e.Data.GetData(DataFormats.FileDrop) is string[] files ? new FileDrop(files, Target) : null;

    private void SetIsDropTarget(bool value) => AssociatedObject.SetValue(IsDropTargetPropertyKey, value);
}
