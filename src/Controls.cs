// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Runtime.InteropServices;
using System.IO;
using Microsoft.Win32;
using Path = System.IO.Path;
using StrokePath = System.Windows.Shapes.Path;
using Forms = System.Windows.Forms;
using Grid = System.Windows.Controls.Grid;
using Calendar = System.Windows.Controls.Calendar;

namespace Rixu
{
    public partial class Main : Window
    {
        void FormStyles()
        {
            string themes = @"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style x:Key='pickrow' TargetType='ComboBoxItem'>
 <Setter Property='Foreground' Value='$ink'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'>
  <Border x:Name='bg' Background='$paper' CornerRadius='4' Padding='10,7'><ContentPresenter/></Border>
  <ControlTemplate.Triggers>
   <Trigger Property='IsSelected' Value='True'><Setter Property='Foreground' Value='$blue'/><Setter TargetName='bg' Property='Background' Value='$tint'/></Trigger>
   <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='bg' Property='Background' Value='$hover'/></Trigger>
  </ControlTemplate.Triggers>
 </ControlTemplate></Setter.Value></Setter>
</Style>
<Style x:Key='pick' TargetType='ComboBox'>
 <Setter Property='Foreground' Value='$ink'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'>
  <Grid>
    <ToggleButton x:Name='toggle' Cursor='Hand' Focusable='False' ClickMode='Press' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
      <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'>
       <Border Background='$paper' CornerRadius='6' BorderThickness='1' BorderBrush='$line' x:Name='bg'>
        <Path Data='M 0 0 L 4 4 L 8 0' Stroke='$muted' StrokeThickness='1.5' VerticalAlignment='Center' HorizontalAlignment='Right' Margin='0,0,12,0'/>
       </Border>
       <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bg' Property='BorderBrush' Value='$weak'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='bg' Property='BorderBrush' Value='$blue'/></Trigger>
       </ControlTemplate.Triggers>
      </ControlTemplate></ToggleButton.Template>
    </ToggleButton>
    <TextBlock Margin='11,0,29,0' Text='{TemplateBinding SelectionBoxItem}' VerticalAlignment='Center' TextTrimming='CharacterEllipsis' IsHitTestVisible='False'/>
    <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False'>
     <Border Margin='0,2,0,2' CornerRadius='7' Padding='4' Background='$paper' BorderThickness='1' BorderBrush='$line' MinWidth='{TemplateBinding ActualWidth}' MaxWidth='440'>
      <ScrollViewer VerticalScrollBarVisibility='Auto' MaxHeight='305' CanContentScroll='True'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/></ScrollViewer>
     </Border>
    </Popup>
  </Grid>
  <ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.65'/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></Setter.Value></Setter>
</Style>
<Style x:Key='date' TargetType='DatePicker'>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='DatePicker'>
   <Border x:Name='edge' CornerRadius='6' BorderBrush='$line' BorderThickness='1' Background='$paper'>
   <Grid x:Name='PART_Root'>
    <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='32'/></Grid.ColumnDefinitions>
    <DatePickerTextBox x:Name='PART_TextBox' Foreground='$ink' Background='Transparent' VerticalContentAlignment='Center' Padding='0' BorderThickness='0' CaretBrush='$ink'>
     <DatePickerTextBox.Template><ControlTemplate TargetType='DatePickerTextBox'>
       <Grid Margin='9,0,0,0'>
        <ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center'/>
        <TextBlock x:Name='ph' IsHitTestVisible='False' Text='选择日期' Foreground='$weak' VerticalAlignment='Center' Visibility='Collapsed'/>
       </Grid>
       <ControlTemplate.Triggers><Trigger Property='Text' Value=''><Setter TargetName='ph' Property='Visibility' Value='Visible'/></Trigger></ControlTemplate.Triggers>
     </ControlTemplate></DatePickerTextBox.Template>
    </DatePickerTextBox>
    <Button x:Name='PART_Button' Grid.Column='1' Cursor='Hand' ToolTip='选择日期' Focusable='False'>
     <Button.Template><ControlTemplate TargetType='Button'>
      <Border x:Name='bt' CornerRadius='5' Background='Transparent'><Path Stroke='$muted' StrokeThickness='1.35' VerticalAlignment='Center' HorizontalAlignment='Center' Data='M 1,3 H 15 V 16 H 1 Z M 1,7 H 15 M 4,1 V 5 M 12,1 V 5'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bt' Property='Background' Value='$hover'/></Trigger></ControlTemplate.Triggers>
     </ControlTemplate></Button.Template>
    </Button>
    <Popup x:Name='PART_Popup' Placement='Bottom' AllowsTransparency='True' StaysOpen='False'/>
   </Grid>
   </Border>
   <ControlTemplate.Triggers>
    <Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter Property='BorderBrush' TargetName='edge' Value='$blue'/></Trigger>
    <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.65'/></Trigger>
   </ControlTemplate.Triggers>
 </ControlTemplate></Setter.Value></Setter>
</Style>
<Style TargetType='ScrollBar' x:Key='slim'>
 <Setter Property='Width' Value='9'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
  <Grid Background='Transparent'>
    <Track x:Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
     <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb MinHeight='16'><Thumb.Template><ControlTemplate TargetType='Thumb'>
      <Border CornerRadius='3' Background='$weak' Opacity='.32' Margin='2,1'/>
     </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
    </Track>
  </Grid>
 </ControlTemplate></Setter.Value></Setter>
</Style>
</ResourceDictionary>";
            themes = themes.Replace("$ink", ink).Replace("$muted", muted).Replace("$paper", paper).Replace("$line", line).Replace("$weak", weak).Replace("$hover", hover).Replace("$blue", blue).Replace("$tint", tint);
            var res = (ResourceDictionary)XamlReader.Parse(themes);
            foreach (string key in new[]
            {
                "pick",
                "pickrow",
                "date",
                "slim"
            }

            )
                Resources[key] = res[key];
            Resources[typeof(ScrollBar)] = res["slim"];
        }
    }
}
