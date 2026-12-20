using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace CyberScrcpy
{
    public static class ThemeEngine
    {
        private static Color ParseColor(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        private static SolidColorBrush MakeBrush(string hex, double opacity)
        {
            Color c = ParseColor(hex);
            var b = new SolidColorBrush(c);
            b.Opacity = opacity;
            return b;
        }

        private static Color BlendColors(Color a, Color b, double t)
        {
            byte r = (byte)Math.Round(a.R + (b.R - a.R) * t);
            byte g = (byte)Math.Round(a.G + (b.G - a.G) * t);
            byte bl = (byte)Math.Round(a.B + (b.B - a.B) * t);
            return Color.FromRgb(r, g, bl);
        }

        private static LinearGradientBrush MakeGrad(Color start, Color end, double angleDeg)
        {
            var lg = new LinearGradientBrush(start, end, angleDeg);
            lg.Freeze();
            return lg;
        }

        public static void InitializeStyles(ResourceDictionary resources)
        {
            ApplyTheme(resources, CyberTheme.GetPresets()[0]);

            string xaml = @"
<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">

    <Style TargetType=""{x:Type TextBlock}"">
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimaryBrush}""/>
        <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    </Style>

    <Style TargetType=""{x:Type TextBox}"">
        <Setter Property=""Background"" Value=""{DynamicResource BgInputBrush}""/>
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimaryBrush}""/>
        <Setter Property=""BorderBrush"" Value=""{DynamicResource BorderNeonBrush}""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Padding"" Value=""8,5""/>
        <Setter Property=""CaretBrush"" Value=""{DynamicResource AccentSecondaryBrush}""/>
        <Setter Property=""SelectionBrush"" Value=""{DynamicResource AccentSecondaryBrush}""/>
        <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type TextBox}"">
                    <Border Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""3"">
                        <ScrollViewer x:Name=""PART_ContentHost"" Margin=""2,0""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsFocused"" Value=""True"">
                            <Setter Property=""BorderBrush"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""CyberButton"" TargetType=""{x:Type Button}"">
        <Setter Property=""Background"" Value=""{DynamicResource BgCardBrush}""/>
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimaryBrush}""/>
        <Setter Property=""BorderBrush"" Value=""{DynamicResource BorderNeonBrush}""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Padding"" Value=""12,6""/>
        <Setter Property=""FontWeight"" Value=""SemiBold""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Button}"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""5"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                            <Setter Property=""Foreground"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.8""/>
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.4""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""CyberPrimaryButton"" TargetType=""{x:Type Button}"" BasedOn=""{StaticResource CyberButton}"">
        <Setter Property=""Background"" Value=""{DynamicResource PrimaryGradBrush}""/>
        <Setter Property=""Foreground"" Value=""#080A0F""/>
        <Setter Property=""BorderBrush"" Value=""{DynamicResource AccentPrimaryBrush}""/>
        <Setter Property=""FontWeight"" Value=""Bold""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Button}"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""1"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.9""/>
                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.35""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""CyberAlertButton"" TargetType=""{x:Type Button}"" BasedOn=""{StaticResource CyberButton}"">
        <Setter Property=""Background"" Value=""{DynamicResource BgCardBrush}""/>
        <Setter Property=""Foreground"" Value=""{DynamicResource AccentAlertBrush}""/>
        <Setter Property=""BorderBrush"" Value=""{DynamicResource AccentAlertBrush}""/>
        <Setter Property=""FontWeight"" Value=""Bold""/>
    </Style>

    <Style x:Key=""CyberHelpButton"" TargetType=""{x:Type Button}"">
        <Setter Property=""Width"" Value=""20""/>
        <Setter Property=""Height"" Value=""20""/>
        <Setter Property=""Margin"" Value=""6,0,0,0""/>
        <Setter Property=""Foreground"" Value=""{DynamicResource TextMutedBrush}""/>
        <Setter Property=""Background"" Value=""{DynamicResource BgInputBrush}""/>
        <Setter Property=""BorderBrush"" Value=""{DynamicResource BorderNeonBrush}""/>
        <Setter Property=""FontSize"" Value=""11""/>
        <Setter Property=""FontWeight"" Value=""Bold""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""VerticalAlignment"" Value=""Center""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Button}"">
                    <Border x:Name=""bd"" Width=""20"" Height=""20"" CornerRadius=""10""
                            Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""1"">
                        <TextBlock Text=""?"" FontSize=""11"" FontWeight=""Bold""
                                   Foreground=""{TemplateBinding Foreground}""
                                   HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                            <Setter Property=""Foreground"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type CheckBox}"">
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimaryBrush}""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
        <Setter Property=""Margin"" Value=""0,4""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type CheckBox}"">
                    <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
                        <Border x:Name=""box"" Width=""16"" Height=""16"" CornerRadius=""2""
                                Background=""{DynamicResource BgInputBrush}""
                                BorderBrush=""{DynamicResource BorderNeonBrush}"" BorderThickness=""1.5""
                                VerticalAlignment=""Center"" Margin=""0,0,8,0"">
                            <Path x:Name=""check"" Data=""M 3,8 L 6.5,11.5 L 13,4.5""
                                  Stroke=""#080A0F"" StrokeThickness=""2.2"" Visibility=""Collapsed""/>
                        </Border>
                        <ContentPresenter VerticalAlignment=""Center""/>
                    </StackPanel>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsChecked"" Value=""True"">
                            <Setter TargetName=""box"" Property=""Background"" Value=""{DynamicResource AccentPrimaryBrush}""/>
                            <Setter TargetName=""box"" Property=""BorderBrush"" Value=""{DynamicResource AccentPrimaryBrush}""/>
                            <Setter TargetName=""check"" Property=""Visibility"" Value=""Visible""/>
                        </Trigger>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""box"" Property=""BorderBrush"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type ComboBoxItem}"">
        <Setter Property=""Background"" Value=""{DynamicResource BgPanelBrush}""/>
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimaryBrush}""/>
        <Setter Property=""Padding"" Value=""8,6""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type ComboBoxItem}"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsHighlighted"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource BgCardBrush}""/>
                            <Setter Property=""Foreground"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                        </Trigger>
                        <Trigger Property=""IsSelected"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource BgCardBrush}""/>
                            <Setter Property=""Foreground"" Value=""{DynamicResource AccentPrimaryBrush}""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type ComboBox}"">
        <Setter Property=""Background"" Value=""{DynamicResource BgInputBrush}""/>
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimaryBrush}""/>
        <Setter Property=""BorderBrush"" Value=""{DynamicResource BorderNeonBrush}""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Padding"" Value=""8,5""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type ComboBox}"">
                    <Grid>
                        <ToggleButton x:Name=""ToggleButton""
                                      IsChecked=""{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}""
                                      Focusable=""False"" ClickMode=""Press"">
                            <ToggleButton.Template>
                                <ControlTemplate TargetType=""ToggleButton"">
                                    <Border x:Name=""bd"" Background=""{DynamicResource BgInputBrush}""
                                            BorderBrush=""{DynamicResource BorderNeonBrush}""
                                            BorderThickness=""1"" CornerRadius=""3"">
                                        <Grid>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition Width=""*""/>
                                                <ColumnDefinition Width=""24""/>
                                            </Grid.ColumnDefinitions>
                                            <Path Grid.Column=""1"" Data=""M 0,0 L 4,4 L 8,0 Z""
                                                  Fill=""{DynamicResource AccentSecondaryBrush}""
                                                  HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                                        </Grid>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property=""IsMouseOver"" Value=""True"">
                                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </ToggleButton.Template>
                        </ToggleButton>
                        <ContentPresenter IsHitTestVisible=""False""
                                          Content=""{TemplateBinding SelectionBoxItem}""
                                          ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}""
                                          Margin=""8,4,26,4"" VerticalAlignment=""Center"" HorizontalAlignment=""Left""/>
                        <Popup x:Name=""Popup"" Placement=""Bottom"" IsOpen=""{TemplateBinding IsDropDownOpen}""
                               AllowsTransparency=""True"" Focusable=""False"" PopupAnimation=""Fade"">
                            <Border MinWidth=""{TemplateBinding ActualWidth}"" MaxHeight=""280""
                                    Background=""{DynamicResource BgPanelBrush}""
                                    BorderBrush=""{DynamicResource AccentSecondaryBrush}""
                                    BorderThickness=""1"" CornerRadius=""3"" Margin=""0,2,0,0"">
                                <ScrollViewer VerticalScrollBarVisibility=""Auto"">
                                    <StackPanel IsItemsHost=""True"" KeyboardNavigation.DirectionalNavigation=""Contained""/>
                                </ScrollViewer>
                            </Border>
                        </Popup>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type Slider}"">
        <Setter Property=""IsSnapToTickEnabled"" Value=""True""/>
        <Setter Property=""VerticalAlignment"" Value=""Center""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Slider}"">
                    <Grid VerticalAlignment=""Center"" Height=""22"">
                        <Border Height=""4"" CornerRadius=""2"" Background=""{DynamicResource BgInputBrush}""
                                BorderBrush=""{DynamicResource BorderNeonBrush}"" BorderThickness=""1""/>
                        <Track x:Name=""PART_Track"">
                            <Track.DecreaseRepeatButton>
                                <RepeatButton Command=""Slider.DecreaseLarge"" Opacity=""0""/>
                            </Track.DecreaseRepeatButton>
                            <Track.IncreaseRepeatButton>
                                <RepeatButton Command=""Slider.IncreaseLarge"" Opacity=""0""/>
                            </Track.IncreaseRepeatButton>
                            <Track.Thumb>
                                <Thumb Width=""14"" Height=""14"">
                                    <Thumb.Template>
                                        <ControlTemplate TargetType=""Thumb"">
                                            <Border Background=""{DynamicResource AccentPrimaryBrush}""
                                                    BorderBrush=""{DynamicResource AccentSecondaryBrush}""
                                                    BorderThickness=""1.5"" CornerRadius=""2""/>
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type TabControl}"">
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
    </Style>

    <Style TargetType=""{x:Type TabItem}"">
        <Setter Property=""Foreground"" Value=""{DynamicResource TextMutedBrush}""/>
        <Setter Property=""FontWeight"" Value=""SemiBold""/>
        <Setter Property=""FontSize"" Value=""12""/>
        <Setter Property=""Padding"" Value=""12,7""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type TabItem}"">
                    <Border x:Name=""bd"" Background=""{DynamicResource BgPanelBrush}""
                            BorderBrush=""{DynamicResource BorderNeonBrush}""
                            BorderThickness=""1,1,1,0"" CornerRadius=""3,3,0,0""
                            Margin=""0,0,4,0"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter ContentSource=""Header"" HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsSelected"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""{DynamicResource BgCardBrush}""/>
                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""{DynamicResource AccentPrimaryBrush}""/>
                            <Setter Property=""Foreground"" Value=""{DynamicResource AccentPrimaryBrush}""/>
                        </Trigger>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter Property=""Foreground"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type ListBoxItem}"">
        <Setter Property=""Background"" Value=""{DynamicResource BgCardBrush}""/>
        <Setter Property=""Foreground"" Value=""{DynamicResource TextPrimaryBrush}""/>
        <Setter Property=""BorderBrush"" Value=""{DynamicResource BorderNeonBrush}""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Padding"" Value=""8,6""/>
        <Setter Property=""Margin"" Value=""0,0,0,4""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type ListBoxItem}"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""5"" Padding=""{TemplateBinding Padding}"">
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width=""3""/>
                                <ColumnDefinition Width=""*""/>
                            </Grid.ColumnDefinitions>
                            <Border x:Name=""bar"" Grid.Column=""0"" Background=""Transparent"" CornerRadius=""1"" Margin=""0,0,7,0""/>
                            <ContentPresenter Grid.Column=""1""/>
                        </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""{DynamicResource AccentSecondaryBrush}""/>
                        </Trigger>
                        <Trigger Property=""IsSelected"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""{DynamicResource AccentPrimaryBrush}""/>
                            <Setter TargetName=""bar"" Property=""Background"" Value=""{DynamicResource AccentPrimaryBrush}""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type ScrollBar}"">
        <Setter Property=""Width"" Value=""8""/>
        <Setter Property=""MinWidth"" Value=""8""/>
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type ScrollBar}"">
                    <Grid Background=""Transparent"">
                        <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
                            <Track.Thumb>
                                <Thumb>
                                    <Thumb.Template>
                                        <ControlTemplate TargetType=""Thumb"">
                                            <Border Background=""{DynamicResource BorderNeonBrush}"" CornerRadius=""4"" Margin=""1""/>
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
</ResourceDictionary>";

            var dict = (ResourceDictionary)XamlReader.Parse(xaml);
            resources.MergedDictionaries.Add(dict);
        }

        public static void ApplyTheme(ResourceDictionary resources, CyberTheme theme)
        {
            Color bgMain = ParseColor(theme.BgMain);
            Color bgPanel = ParseColor(theme.BgPanel);
            Color bgCard = ParseColor(theme.BgCard);
            Color border = ParseColor(theme.BorderNeon);
            Color acc1 = ParseColor(theme.AccentPrimary);
            Color acc2 = ParseColor(theme.AccentSecondary);

            resources["BgMainBrush"] = MakeBrush(theme.BgMain, 1.0);
            resources["BgPanelBrush"] = MakeBrush(theme.BgPanel, 1.0);
            resources["BgCardBrush"] = MakeBrush(theme.BgCard, 1.0);
            resources["BgInputBrush"] = MakeBrush(theme.BgInput, 1.0);
            resources["BorderNeonBrush"] = MakeBrush(theme.BorderNeon, 1.0);
            resources["AccentPrimaryBrush"] = MakeBrush(theme.AccentPrimary, 1.0);
            resources["AccentSecondaryBrush"] = MakeBrush(theme.AccentSecondary, 1.0);
            resources["AccentAlertBrush"] = MakeBrush(theme.AccentAlert, 1.0);
            resources["TextPrimaryBrush"] = MakeBrush(theme.TextPrimary, 1.0);
            resources["TextMutedBrush"] = MakeBrush(theme.TextMuted, 1.0);

            resources["BgMainGradBrush"] = MakeGrad(bgMain, BlendColors(bgPanel, bgMain, 0.35), 45);
            resources["BgCardGradBrush"] = MakeGrad(BlendColors(bgCard, acc2, 0.04), bgPanel, 90);
            resources["BgHeaderGradBrush"] = MakeGrad(bgPanel, BlendColors(bgCard, acc2, 0.12), 0);
            resources["PrimaryGradBrush"] = MakeGrad(acc1, BlendColors(acc1, acc2, 0.35), 0);
            resources["BorderGradBrush"] = MakeGrad(BlendColors(acc2, border, 0.55), border, 45);
            resources["PopupGradBrush"] = MakeGrad(bgCard, bgMain, 90);
        }
    }
}
