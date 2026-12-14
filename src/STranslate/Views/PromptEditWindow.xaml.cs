using CommunityToolkit.Mvvm.DependencyInjection;
using STranslate.Controls;
using STranslate.Core;
using STranslate.Helpers;
using STranslate.Plugin;
using STranslate.ViewModels;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace STranslate.Views;

public partial class PromptEditWindow
{
    private readonly PromptEditViewModel _viewModel;
    private bool _isDisposed;

    public PromptEditWindow(ObservableCollection<Prompt> prompts, List<string>? roles = default)
    {
        InitializeComponent();

        if (Ioc.Default.GetService<Settings>() is { } settings)
            WindowBackdropService.ApplyToWindow(this, settings.WindowBackdrop);

        _viewModel = new PromptEditViewModel(prompts, roles);
        DataContext = _viewModel;
    }

    private void OnRenamePromptClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: Prompt clickedPrompt })
            PromptListBox.SelectedItem = clickedPrompt;

        BeginRenameSelectedPrompt();
    }

    private void OnPromptListBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.F2)
            return;

        BeginRenameSelectedPrompt();
        e.Handled = true;
    }

    private void BeginRenameSelectedPrompt()
    {
        if (PromptListBox.SelectedItem is null)
            return;

        if (PromptListBox.ItemContainerGenerator.ContainerFromItem(PromptListBox.SelectedItem) is DependencyObject container)
        {
            var editable = FindVisualChild<EditableTextBlock>(container);
            if (editable is not null && editable.BeginEditCommand.CanExecute(null))
            {
                editable.BeginEditCommand.Execute(null);
                return;
            }
        }

        PromptNameTextBox.Focus();
        PromptNameTextBox.SelectAll();
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T target)
                return target;

            var nested = FindVisualChild<T>(child);
            if (nested is not null)
                return nested;
        }
        return null;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);

        if (!e.Cancel)
            ModernWindowLifecycle.DetachModernWindowStyle(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        // 统一释放 VM：无论用户走 Save / Cancel / 标题栏 X / Alt+F4 哪条关闭路径，
        // 都在此处释放一次，取消 Prompts/PromptItems.CollectionChanged 与
        // 各 Prompt.PropertyChanged 订阅，避免被单例持有的 Prompt 集合反向钉住 VM。
        ModernWindowLifecycle.Release(this, ReleaseViewModel);
        base.OnClosed(e);
    }

    private void ReleaseViewModel()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        _viewModel.Dispose();
    }}
