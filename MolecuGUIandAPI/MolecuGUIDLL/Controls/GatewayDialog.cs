using MolekuGUIDLL.Utilities;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace MolekuGUIDLL.Controls
{
    public enum DialogKind { Error, Warning, Information, Question }

    public enum StatusLevel { Ok, Warning, Missing }

    public class StatusItem
    {
        public string Label { get; set; }
        public StatusLevel Level { get; set; }
        public string Text { get; set; }
    }

    public class ChangeItem
    {
        public string Name { get; set; }
        public string Detail { get; set; }
        public string NewValue { get; set; }
    }

    /// <summary>
    /// Content of a <see cref="GatewayDialog"/>. Texts support **bold** markup; lines starting with "• " are bullets.
    /// </summary>
    public class DialogSpec
    {
        public DialogKind Kind { get; set; } = DialogKind.Warning;
        public string Title { get; set; }
        public string Heading { get; set; }
        public List<StatusItem> Status { get; set; } = new List<StatusItem>();
        public List<ChangeItem> Changes { get; set; } = new List<ChangeItem>();
        public List<string> Lines { get; set; } = new List<string>();
        public string HelpPage { get; set; }

        /// <summary>The first button is the default, the last one is triggered by Esc.</summary>
        public string[] Buttons { get; set; } = { "OK" };
    }

    /// <summary>
    /// Message box with a heading, a USB/Ethernet status block, bullet lists, bold text and a user manual link.
    /// </summary>
    public class GatewayDialog : Window
    {
        private static readonly Brush OkBrush = new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x10));
        private static readonly Brush WarningBrush = new SolidColorBrush(Color.FromRgb(0xC1, 0x7A, 0x00));
        private static readonly Brush ErrorBrush = new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C));
        private static readonly Brush InfoBrush = new SolidColorBrush(Color.FromRgb(0x00, 0x5F, 0xB8));
        private static readonly Brush FooterBrush = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
        private static readonly Brush StatusBackground = new SolidColorBrush(Color.FromRgb(0xF7, 0xF7, 0xF7));
        private static readonly Brush StatusBorder = new SolidColorBrush(Color.FromRgb(0xDD, 0xDD, 0xDD));
        private static readonly Brush DetailBrush = new SolidColorBrush(Color.FromRgb(0x6E, 0x6E, 0x6E));

        /// <summary>Text of the clicked button, or null if the dialog was closed.</summary>
        public string Result { get; private set; }

        public static string Show(DialogSpec spec)
        {
            var dialog = new GatewayDialog(spec);
            var owner = Application.Current?.MainWindow;
            if (owner != null && owner != dialog && owner.IsVisible)
            {
                dialog.Owner = owner;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            dialog.ShowDialog();
            return dialog.Result;
        }

        /// <summary>Builds the dialog content without showing it (used for previews).</summary>
        public static FrameworkElement BuildContent(DialogSpec spec)
        {
            var dialog = new GatewayDialog(spec);
            var content = (FrameworkElement)dialog.Content;
            dialog.Content = null;
            return content;
        }

        private GatewayDialog(DialogSpec spec)
        {
            Title = spec.Title;
            SizeToContent = SizeToContent.Height;
            Width = 500;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ShowInTaskbar = false;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 13;

            var root = new DockPanel { Background = Brushes.White };

            var footer = BuildFooter(spec);
            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(footer);

            var body = new Grid { Margin = new Thickness(20, 18, 24, 18) };
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var icon = BuildIcon(spec.Kind);
            body.Children.Add(icon);

            var content = new StackPanel { Margin = new Thickness(14, 0, 0, 0) };
            Grid.SetColumn(content, 1);
            body.Children.Add(content);

            var heading = Rich(spec.Heading);
            heading.FontSize = 15;
            heading.FontWeight = FontWeights.SemiBold;
            heading.Margin = new Thickness(0, 2, 0, 10);
            content.Children.Add(heading);

            if (spec.Status.Count > 0)
                content.Children.Add(BuildStatus(spec.Status));

            if (spec.Changes.Count > 0)
                content.Children.Add(BuildChanges(spec.Changes));

            foreach (string line in spec.Lines)
                content.Children.Add(BuildLine(line));

            root.Children.Add(body);
            Content = root;
        }

        private static FrameworkElement BuildIcon(DialogKind kind)
        {
            string glyph;
            Brush brush;
            switch (kind)
            {
                case DialogKind.Error: glyph = "\uEA39"; brush = ErrorBrush; break;
                case DialogKind.Information: glyph = "\uE946"; brush = InfoBrush; break;
                case DialogKind.Question: glyph = "\uE9CE"; brush = InfoBrush; break;
                default: glyph = "\uE7BA"; brush = WarningBrush; break;
            }

            return new TextBlock
            {
                Text = glyph,
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 32,
                Foreground = brush,
                VerticalAlignment = VerticalAlignment.Top
            };
        }

        private static FrameworkElement BuildStatus(List<StatusItem> items)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            for (int i = 0; i < items.Count; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var item = items[i];

                var label = new TextBlock { Text = item.Label, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 2, 16, 2) };
                Grid.SetRow(label, i);
                grid.Children.Add(label);

                string symbol;
                Brush brush;
                switch (item.Level)
                {
                    case StatusLevel.Ok: symbol = "\u2714"; brush = OkBrush; break;
                    case StatusLevel.Warning: symbol = "\u26A0"; brush = WarningBrush; break;
                    default: symbol = "\u2716"; brush = ErrorBrush; break;
                }

                var mark = new TextBlock { Text = symbol, Foreground = brush, FontFamily = new FontFamily("Segoe UI Symbol"), Margin = new Thickness(0, 2, 8, 2) };
                Grid.SetRow(mark, i);
                Grid.SetColumn(mark, 1);
                grid.Children.Add(mark);

                var text = Rich(item.Text);
                text.Foreground = brush;
                text.Margin = new Thickness(0, 2, 0, 2);
                Grid.SetRow(text, i);
                Grid.SetColumn(text, 2);
                grid.Children.Add(text);
            }

            return new Border
            {
                Child = grid,
                Background = StatusBackground,
                BorderBrush = StatusBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 12)
            };
        }

        private static FrameworkElement BuildChanges(List<ChangeItem> items)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            panel.Children.Add(new TextBlock { Text = "Changes", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });

            var grid = new Grid { Margin = new Thickness(4, 0, 0, 0) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            for (int i = 0; i < items.Count; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var item = items[i];

                var adapter = new StackPanel { Margin = new Thickness(0, 3, 12, 3) };
                adapter.Children.Add(new TextBlock { Text = item.Name, FontWeight = FontWeights.Bold });
                adapter.Children.Add(new TextBlock
                {
                    Text = item.Detail,
                    Foreground = DetailBrush,
                    FontSize = 12,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    ToolTip = item.Detail
                });
                Grid.SetRow(adapter, i);
                grid.Children.Add(adapter);

                var arrow = new TextBlock { Text = "\u2192", Foreground = DetailBrush, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 3, 10, 3) };
                Grid.SetRow(arrow, i);
                Grid.SetColumn(arrow, 1);
                grid.Children.Add(arrow);

                var value = new TextBlock { Text = item.NewValue, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 3, 0, 3) };
                Grid.SetRow(value, i);
                Grid.SetColumn(value, 2);
                grid.Children.Add(value);
            }

            panel.Children.Add(grid);
            return panel;
        }

        private static FrameworkElement BuildLine(string line)
        {
            if (string.IsNullOrEmpty(line))
                return new Border { Height = 8 };

            if (!line.StartsWith("• "))
            {
                var paragraph = Rich(line);
                paragraph.Margin = new Thickness(0, 4, 0, 2);
                return paragraph;
            }

            var grid = new Grid { Margin = new Thickness(4, 2, 0, 2) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.Children.Add(new TextBlock { Text = "•" });
            var text = Rich(line.Substring(2));
            Grid.SetColumn(text, 1);
            grid.Children.Add(text);
            return grid;
        }

        private FrameworkElement BuildFooter(DialogSpec spec)
        {
            var footer = new Grid { Background = FooterBrush };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            if (spec.HelpPage != null)
            {
                var link = new Hyperlink(new Run("Open user manual"));
                link.Click += (s, e) => UserManual.Open(spec.HelpPage);
                footer.Children.Add(new TextBlock(link) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 0, 0) });
            }

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 16, 10) };
            Grid.SetColumn(buttons, 1);
            for (int i = 0; i < spec.Buttons.Length; i++)
            {
                string text = spec.Buttons[i];
                var button = new Button
                {
                    Content = text,
                    MinWidth = 88,
                    Padding = new Thickness(12, 4, 12, 4),
                    Margin = new Thickness(8, 0, 0, 0),
                    IsDefault = i == 0,
                    IsCancel = i == spec.Buttons.Length - 1
                };
                button.Click += (s, e) => { Result = text; Close(); };
                buttons.Children.Add(button);
            }
            footer.Children.Add(buttons);
            return footer;
        }

        /// <summary>TextBlock with **bold** markup.</summary>
        private static TextBlock Rich(string text)
        {
            var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
            foreach (string part in Regex.Split(text ?? "", @"(\*\*.+?\*\*)"))
            {
                if (part.Length >= 4 && part.StartsWith("**") && part.EndsWith("**"))
                    block.Inlines.Add(new Bold(new Run(part.Substring(2, part.Length - 4))));
                else if (part.Length > 0)
                    block.Inlines.Add(new Run(part));
            }
            return block;
        }
    }
}
