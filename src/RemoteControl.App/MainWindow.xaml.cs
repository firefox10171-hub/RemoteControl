using System.Windows;
using System.Windows.Input;
using RemoteControl.App.ViewModels;
using RemoteControl.Core.Enums;

namespace RemoteControl.App;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private MainViewModel? ViewModel => DataContext as MainViewModel;

    private (double normX, double normY) GetNormalizedCoordinates(MouseEventArgs e)
    {
        if (ViewportImage.Source == null || ViewportGrid.ActualWidth <= 0 || ViewportGrid.ActualHeight <= 0)
        {
            Point p = e.GetPosition(ViewportGrid);
            return (Math.Clamp(p.X / Math.Max(1, ViewportGrid.ActualWidth), 0.0, 1.0),
                    Math.Clamp(p.Y / Math.Max(1, ViewportGrid.ActualHeight), 0.0, 1.0));
        }

        double containerWidth = ViewportGrid.ActualWidth;
        double containerHeight = ViewportGrid.ActualHeight;

        double imageWidth = ViewportImage.Source.Width;
        double imageHeight = ViewportImage.Source.Height;

        if (imageWidth <= 0 || imageHeight <= 0)
        {
            Point p = e.GetPosition(ViewportGrid);
            return (Math.Clamp(p.X / containerWidth, 0.0, 1.0), Math.Clamp(p.Y / containerHeight, 0.0, 1.0));
        }

        double scale = Math.Min(containerWidth / imageWidth, containerHeight / imageHeight);
        double renderedWidth = imageWidth * scale;
        double renderedHeight = imageHeight * scale;

        double offsetX = (containerWidth - renderedWidth) / 2.0;
        double offsetY = (containerHeight - renderedHeight) / 2.0;

        Point pos = e.GetPosition(ViewportGrid);
        double normX = Math.Clamp((pos.X - offsetX) / renderedWidth, 0.0, 1.0);
        double normY = Math.Clamp((pos.Y - offsetY) / renderedHeight, 0.0, 1.0);

        return (normX, normY);
    }

    private void OnViewportMouseMove(object sender, MouseEventArgs e)
    {
        if (ViewModel == null) return;
        var (normX, normY) = GetNormalizedCoordinates(e);
        ViewModel.SendMouseInput(MouseActionType.Move, normX, normY);
    }

    private void OnViewportMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel == null) return;
        ViewportGrid.Focus();

        var (normX, normY) = GetNormalizedCoordinates(e);
        MouseActionType action = e.ChangedButton switch
        {
            MouseButton.Left => MouseActionType.LeftButtonDown,
            MouseButton.Right => MouseActionType.RightButtonDown,
            MouseButton.Middle => MouseActionType.MiddleButtonDown,
            _ => MouseActionType.LeftButtonDown
        };

        ViewModel.SendMouseInput(action, normX, normY);
    }

    private void OnViewportMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel == null) return;
        var (normX, normY) = GetNormalizedCoordinates(e);
        MouseActionType action = e.ChangedButton switch
        {
            MouseButton.Left => MouseActionType.LeftButtonUp,
            MouseButton.Right => MouseActionType.RightButtonUp,
            MouseButton.Middle => MouseActionType.MiddleButtonUp,
            _ => MouseActionType.LeftButtonUp
        };

        ViewModel.SendMouseInput(action, normX, normY);
    }

    private void OnViewportMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (ViewModel == null) return;
        var (normX, normY) = GetNormalizedCoordinates(e);
        ViewModel.SendMouseInput(MouseActionType.Wheel, normX, normY, e.Delta);
    }

    private void OnViewportKeyDown(object sender, KeyEventArgs e)
    {
        if (ViewModel == null) return;
        int virtualKey = KeyInterop.VirtualKeyFromKey(e.Key);
        ViewModel.SendKeyboardInput(KeyActionType.KeyDown, virtualKey);
    }

    private void OnViewportKeyUp(object sender, KeyEventArgs e)
    {
        if (ViewModel == null) return;
        int virtualKey = KeyInterop.VirtualKeyFromKey(e.Key);
        ViewModel.SendKeyboardInput(KeyActionType.KeyUp, virtualKey);
    }
}
