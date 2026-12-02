using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using PJ.SoftPhoneSdk.PjPhone;
using SoftPhone.Automation;

namespace SoftPhone
{
    public partial class MainWindow : Window
    {
        public static readonly string ProfileRootDir;
        public static string ProfileDir { get; private set; }
        private const string DefaultProfileName = "default";

        static MainWindow()
        {
            ProfileRootDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SoftPhone",
                "profiles");
            if (!Directory.Exists(ProfileRootDir)) Directory.CreateDirectory(ProfileRootDir);
            ProfileDir = Path.Combine(ProfileRootDir, DefaultProfileName);
            EnsureDefaultProfile();
        }

        static void EnsureDefaultProfile()
        {
            var defaultDir = Path.Combine(ProfileRootDir, DefaultProfileName);
            Directory.CreateDirectory(defaultDir);
            foreach (var file in Directory.GetFiles(ProfileRootDir, "*.json"))
            {
                File.Move(file, Path.Combine(defaultDir, Path.GetFileName(file)), true);
            }

            var rootState = Path.Combine(ProfileRootDir, ".state");
            if (File.Exists(rootState))
            {
                File.Move(rootState, Path.Combine(defaultDir, ".state"), true);
            }
        }

        private string _currentProfileName = DefaultProfileName;

        public MainWindow()
        {
            InitializeComponent();
            _currentProfileName = AppConfig.Instance.CurrentProfile;
            if (!Directory.Exists(Path.Combine(ProfileRootDir, _currentProfileName)))
            {
                _currentProfileName = DefaultProfileName;
                AppConfig.Instance.CurrentProfile = _currentProfileName;
                AppConfig.Instance.Save();
            }
            ProfileDir = Path.Combine(ProfileRootDir, _currentProfileName);
            UpdateTitle();
            PhoneApp.Init(!AppConfig.Instance.NoSoundDevice);
        }

        public IEnumerable<PhoneProfile> Profiles
        {
            get
            {
                foreach (var child in PhoneViewContainer.Children)
                {
                    if (child is PhoneView { Profile: not null } pv)
                    {
                        yield return pv.Profile;
                    }
                }
            }
        }

        public PhoneViewModel? GetPhone(string number)
        {
            foreach (var child in PhoneViewContainer.Children)
            {
                if (child is PhoneView { DataContext: PhoneViewModel pvm } && pvm.Profile.Number == number)
                {
                    return pvm;
                }
            }

            return null;
        }

        #region load

        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);
            LoadProfileMenu();
            LoadProfiles();
            RestoreSize();
        }

        void LoadProfileMenu()
        {
            ProfilesMenuItem.Items.Clear();
            foreach (var dir in Directory.GetDirectories(ProfileRootDir).OrderBy(Path.GetFileName))
            {
                var name = Path.GetFileName(dir);
                var item = new MenuItem
                {
                    Header = name,
                    ToggleType = MenuItemToggleType.Radio,
                    GroupName = "Profiles",
                    IsChecked = name == _currentProfileName,
                    Tag = name
                };
                item.Click += ProfileMenuItem_OnClick;
                ProfilesMenuItem.Items.Add(item);
            }
        }

        private async void AddProfile_OnClick(object? sender, RoutedEventArgs e)
        {
            var name = await new NewProfileDialog().ShowDialog<string?>(this);
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            name = name.Trim();
            if (!IsValidProfileName(name))
            {
                var invalidBox = MessageBoxManager.GetMessageBoxStandard(
                    "提示", "Profile名称无效。", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Warning);
                await invalidBox.ShowAsync();
                return;
            }

            var dir = Path.Combine(ProfileRootDir, name);
            if (Directory.Exists(dir))
            {
                var existsBox = MessageBoxManager.GetMessageBoxStandard(
                    "提示", $"Profile“{name}”已存在。", ButtonEnum.Ok);
                await existsBox.ShowAsync();
                return;
            }

            try
            {
                Directory.CreateDirectory(dir);
            }
            catch (Exception ex)
            {
                var errorBox = MessageBoxManager.GetMessageBoxStandard(
                    "错误", $"无法创建Profile：{ex.Message}", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
                await errorBox.ShowAsync();
                return;
            }

            SwitchProfile(name);
        }

        static bool IsValidProfileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                name is "." or ".." ||
                name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return false;
            }

            var root = Path.GetFullPath(ProfileRootDir);
            var fullPath = Path.GetFullPath(Path.Combine(root, name));
            return string.Equals(Path.GetDirectoryName(fullPath), root, StringComparison.Ordinal);
        }

        private async void DeleteCurrentProfile_OnClick(object? sender, RoutedEventArgs e)
        {
            if (_currentProfileName == DefaultProfileName)
            {
                var defaultBox = MessageBoxManager.GetMessageBoxStandard(
                    "提示", "默认Profile不能删除。", ButtonEnum.Ok);
                await defaultBox.ShowAsync();
                return;
            }

            var box = MessageBoxManager.GetMessageBoxStandard(
                "确认",
                $"确定要删除Profile“{_currentProfileName}”及其所有话机配置吗？",
                ButtonEnum.YesNo,
                MsBox.Avalonia.Enums.Icon.Question);
            var result = await box.ShowAsync();
            if (result != ButtonResult.Yes) return;

            StopAutomation_OnClick(null, null!);
            foreach (var child in PhoneViewContainer.Children.OfType<PhoneView>().ToArray())
            {
                child.Dispose();
            }
            PhoneViewContainer.Children.Clear();

            Directory.Delete(Path.Combine(ProfileRootDir, _currentProfileName), true);
            SwitchProfile(DefaultProfileName);
        }

        private void ProfileMenuItem_OnClick(object? sender, RoutedEventArgs e)
        {
            if (sender is not MenuItem { Tag: string name } ||
                !IsValidProfileName(name) ||
                name == _currentProfileName)
            {
                return;
            }
            SwitchProfile(name);
        }

        void SwitchProfile(string name)
        {
            SaveSize(ProfileDir);
            StopAutomation_OnClick(null, null!);
            foreach (var child in PhoneViewContainer.Children.OfType<PhoneView>().ToArray())
            {
                child.Dispose();
            }
            PhoneViewContainer.Children.Clear();

            _currentProfileName = name;
            ProfileDir = Path.Combine(ProfileRootDir, name);
            if (!Directory.Exists(ProfileDir)) Directory.CreateDirectory(ProfileDir);
            AppConfig.Instance.CurrentProfile = name;
            AppConfig.Instance.Save();
            UpdateTitle();
            LoadProfiles();
            LoadProfileMenu();
            RestoreSize();
        }

        void UpdateTitle()
        {
            Title = $"电话中心（{_currentProfileName}）";
        }

        void LoadProfiles()
        {
            var allProfiles = Directory
                .GetFiles(ProfileDir, "*.json")
                .OrderBy(Path.GetFileNameWithoutExtension);
            foreach (var file in allProfiles)
            {
                LoadProfile(file);
            }
        }

        async void RestoreSize()
        {
            try
            {
                var hasSet = false;
                try
                {
                    var state = Path.Combine(ProfileDir, ".state");
                    var lines = await File.ReadAllLinesAsync(state);
                    if (lines.Length == 0) return;
                    var wh = lines[0].Split(',');
                    if (!double.TryParse(wh[0], out var w) ||
                        !double.TryParse(wh[1], out var h)) return;
                    Width = w;
                    Height = h;
                    hasSet = true;
                }
                catch
                {
                    // ignored
                }
                finally
                {
                    if (!hasSet) SizeToContent = SizeToContent.WidthAndHeight;
                }
            }
            catch
            {
                // ignored
            }
        }

        void SaveSize(string? profileDir = null)
        {
            try
            {
                if (Design.IsDesignMode) return;
                var ss = $"{Width},{Height}";
                var state = Path.Combine(profileDir ?? ProfileDir, ".state");
                File.WriteAllText(state, ss);
            }
            catch
            {
                // ignored
            }
        }

        void LoadProfile(string file)
        {
            try
            {
                var profile = JsonSerializer.Deserialize<PhoneProfile>(File.ReadAllText(file));
                if (profile == null) return;

                var phoneView = new PhoneView(profile);
                phoneView.OnRemoveRequest += Pv_OnRemoveRequest;
                PhoneViewContainer.Children.Add(phoneView);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"加载电话配置{file}出错:{ex.Message}");
            }
        }

        #endregion

        #region 增加

        private void AddNew_OnClick(object? sender, RoutedEventArgs e)
        {
            new EditProfile(profile =>
            {
                var pv = new PhoneView(profile);
                pv.OnRemoveRequest += Pv_OnRemoveRequest;
                PhoneViewContainer.Children.Add(pv);
            }).ShowDialog(this);
        }

        private void Pv_OnRemoveRequest(object? sender, EventArgs e)
        {
            if (sender is not PhoneView pv) return;
            var profileFile = Path.Combine(ProfileDir, $"{pv.Profile!.Server}@{pv.Profile.Number}.json");
            File.Delete(profileFile);
            PhoneViewContainer.Children.Remove(pv);
        }

        #endregion

        #region 清空

        private async void CleanAll_OnClick(object? sender, RoutedEventArgs e)
        {
            var box = MessageBoxManager
                .GetMessageBoxStandard("确认",
                    "确定要清空当前Profile的所有话机配置吗？",
                    ButtonEnum.YesNo,
                    MsBox.Avalonia.Enums.Icon.Question);
            var result = await box.ShowAsync();
            if (result == ButtonResult.No) return;
            Directory.Delete(ProfileDir, true);
            Directory.CreateDirectory(ProfileDir);
            foreach (var child in PhoneViewContainer.Children)
            {
                if (child is PhoneView pv)
                {
                    pv.Dispose();
                }
            }

            PhoneViewContainer.Children.Clear();
        }

        #endregion

        #region 退出

        private void Exit_OnClick(object? sender, RoutedEventArgs e)
        {
            Close();
        }

        #endregion

        #region 设置

        private void Setting_OnClick(object? sender, RoutedEventArgs e)
        {
            new Setting().ShowDialog(this);
        }

        #endregion

        #region 自动化

        private void AutoCall_OnClick(object? sender, RoutedEventArgs e)
        {
            new AutoCallWindow().ShowDialog(this);
        }

        private AutomationManager? _callManager;
        private AutomationManager? _pickManager;

        private void StartAutomation_OnClick(object? sender, RoutedEventArgs e)
        {
            StartAutomationMenuItem.IsVisible = false;
            _callManager = new AutomationManager("Call", true, this);
            _pickManager = new AutomationManager("Pickup", false, this);
            _pickManager.Start();
            _callManager.Start();
            StopAutomationMenuItem.IsVisible = true;
        }

        private void StopAutomation_OnClick(object? sender, RoutedEventArgs e)
        {
            StopAutomationMenuItem.IsVisible = false;
            _callManager?.Stop();
            _pickManager?.Stop();
            _callManager = null;
            _pickManager = null;
            StopAutomationMenuItem.IsVisible = false;
            StartAutomationMenuItem.IsVisible = true;
        }

        #endregion

        private void About_OnClick(object? sender, RoutedEventArgs e)
        {
            new AboutWindow().ShowDialog(this);
        }

        private void Window_OnClosing(object? sender, WindowClosingEventArgs e)
        {
            SaveSize();
        }
    }
}