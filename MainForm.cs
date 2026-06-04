using System.Diagnostics;
using System.IO.Compression;

namespace Lab28;

public class MainForm : Form
{
    private ComboBox cmbDrives;
    private TextBox txtPath;
    private TextBox txtDirFilter;
    private TextBox txtFileFilter;
    private ListBox lstDirectories;
    private ListBox lstFiles;
    private TextBox txtProperties;
    private TextBox txtTextPreview;
    private PictureBox picturePreview;
    private CheckBox chkReadOnly;
    private CheckBox chkHidden;
    private CheckBox chkArchive;
    private CheckBox chkSystem;

    private string currentPath = "";
    private string currentPreviewFile = "";

    public MainForm()
    {
        Text = "Лабораторна робота 28 - Операції з файлами та каталогами";
        Width = 1200;
        Height = 760;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 650);

        BuildInterface();
        LoadDrives();
    }

    private void BuildInterface()
    {
        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 4,
            Padding = new Padding(8)
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        Controls.Add(main);

        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        main.SetColumnSpan(topPanel, 3);
        main.Controls.Add(topPanel, 0, 0);

        topPanel.Controls.Add(new Label { Text = "Диск:", AutoSize = true, Padding = new Padding(0, 9, 0, 0) });
        cmbDrives = new ComboBox { Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbDrives.SelectedIndexChanged += CmbDrives_SelectedIndexChanged;
        topPanel.Controls.Add(cmbDrives);

        topPanel.Controls.Add(new Label { Text = "Шлях:", AutoSize = true, Padding = new Padding(10, 9, 0, 0) });
        txtPath = new TextBox { Width = 610, ReadOnly = true };
        topPanel.Controls.Add(txtPath);

        topPanel.Controls.Add(MakeButton("Відкрити шлях", OpenCurrentPath));
        topPanel.Controls.Add(MakeButton("Назад", GoUp));
        topPanel.Controls.Add(MakeButton("Оновити", RefreshLists));

        var filterPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        main.SetColumnSpan(filterPanel, 3);
        main.Controls.Add(filterPanel, 0, 1);

        filterPanel.Controls.Add(new Label { Text = "Фільтр каталогів:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        txtDirFilter = new TextBox { Width = 180, Text = "*" };
        txtDirFilter.TextChanged += (_, _) => RefreshLists();
        filterPanel.Controls.Add(txtDirFilter);

        filterPanel.Controls.Add(new Label { Text = "Фільтр файлів:", AutoSize = true, Padding = new Padding(20, 8, 0, 0) });
        txtFileFilter = new TextBox { Width = 180, Text = "*.*" };
        txtFileFilter.TextChanged += (_, _) => RefreshLists();
        filterPanel.Controls.Add(txtFileFilter);

        filterPanel.Controls.Add(new Label
        {
            Text = "Приклади: *.txt, *.jpg, data*",
            AutoSize = true,
            Padding = new Padding(20, 8, 0, 0)
        });

        var dirsPanel = CreateGroup("Каталоги");
        lstDirectories = new ListBox { Dock = DockStyle.Fill };
        lstDirectories.SelectedIndexChanged += (_, _) => ShowSelectedDirectoryInfo();
        lstDirectories.DoubleClick += (_, _) => OpenSelectedDirectory();
        dirsPanel.Controls.Add(lstDirectories);
        main.Controls.Add(dirsPanel, 0, 2);

        var filesPanel = CreateGroup("Файли");
        lstFiles = new ListBox { Dock = DockStyle.Fill };
        lstFiles.SelectedIndexChanged += (_, _) => ShowSelectedFileInfo();
        lstFiles.DoubleClick += (_, _) => PreviewSelectedFile();
        filesPanel.Controls.Add(lstFiles);
        main.Controls.Add(filesPanel, 1, 2);

        var rightPanel = new TabControl { Dock = DockStyle.Fill };
        main.Controls.Add(rightPanel, 2, 2);

        var pageInfo = new TabPage("Властивості");
        txtProperties = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            ReadOnly = true
        };
        pageInfo.Controls.Add(txtProperties);
        rightPanel.TabPages.Add(pageInfo);

        var pageText = new TabPage("Текстовий файл");
        txtTextPreview = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false
        };
        pageText.Controls.Add(txtTextPreview);
        rightPanel.TabPages.Add(pageText);

        var pageImage = new TabPage("Зображення");
        picturePreview = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle
        };
        pageImage.Controls.Add(picturePreview);
        rightPanel.TabPages.Add(pageImage);

        var actions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 2,
            Padding = new Padding(0, 8, 0, 0)
        };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        actions.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        actions.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        main.SetColumnSpan(actions, 3);
        main.Controls.Add(actions, 0, 3);

        actions.Controls.Add(MakeGroupWithButtons("Каталоги", new[]
        {
            ("Створити", (Action)CreateDirectoryAction),
            ("Копіювати", CopyDirectoryAction),
            ("Перенести", MoveDirectoryAction),
            ("Видалити", DeleteDirectoryAction)
        }), 0, 0);
        actions.SetRowSpan(actions.GetControlFromPosition(0, 0), 2);

        actions.Controls.Add(MakeGroupWithButtons("Файли", new[]
        {
            ("Створити", (Action)CreateFileAction),
            ("Копіювати", CopyFileAction),
            ("Перенести", MoveFileAction),
            ("Видалити", DeleteFileAction)
        }), 1, 0);
        actions.SetRowSpan(actions.GetControlFromPosition(1, 0), 2);

        var attrGroup = CreateGroup("Атрибути");
        var attrPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        chkReadOnly = new CheckBox { Text = "ReadOnly", AutoSize = true };
        chkHidden = new CheckBox { Text = "Hidden", AutoSize = true };
        chkArchive = new CheckBox { Text = "Archive", AutoSize = true };
        chkSystem = new CheckBox { Text = "System", AutoSize = true };
        attrPanel.Controls.Add(chkReadOnly);
        attrPanel.Controls.Add(chkHidden);
        attrPanel.Controls.Add(chkArchive);
        attrPanel.Controls.Add(chkSystem);
        attrPanel.Controls.Add(MakeButton("Застосувати", ApplyAttributesAction));
        attrGroup.Controls.Add(attrPanel);
        actions.Controls.Add(attrGroup, 2, 0);

        var extraGroup = CreateGroup("Додатково");
        var extraPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        extraPanel.Controls.Add(MakeButton("Зберегти текст", SaveTextFileAction));
        extraPanel.Controls.Add(MakeButton("Архівувати ZIP", ZipSelectedAction));
        extraPanel.Controls.Add(MakeButton("Розпакувати ZIP", ExtractZipAction));
        extraGroup.Controls.Add(extraPanel);
        actions.Controls.Add(extraGroup, 2, 1);
        actions.SetColumnSpan(extraGroup, 2);
    }

    private GroupBox CreateGroup(string title)
    {
        return new GroupBox { Text = title, Dock = DockStyle.Fill, Padding = new Padding(8) };
    }

    private Button MakeButton(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 28, Margin = new Padding(4) };
        button.Click += (_, _) => SafeRun(action);
        return button;
    }

    private GroupBox MakeGroupWithButtons(string title, (string text, Action action)[] buttons)
    {
        var group = CreateGroup(title);
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        foreach (var item in buttons)
        {
            panel.Controls.Add(MakeButton(item.text, item.action));
        }
        group.Controls.Add(panel);
        return group;
    }

    private void SafeRun(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadDrives()
    {
        cmbDrives.Items.Clear();
        foreach (var drive in DriveInfo.GetDrives())
        {
            cmbDrives.Items.Add(drive.Name);
        }

        if (cmbDrives.Items.Count > 0)
        {
            cmbDrives.SelectedIndex = 0;
        }
    }

    private void CmbDrives_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (cmbDrives.SelectedItem == null)
        {
            return;
        }

        currentPath = cmbDrives.SelectedItem.ToString()!;
        RefreshLists();
        ShowDriveInfo(currentPath);
    }

    private void RefreshLists()
    {
        if (string.IsNullOrWhiteSpace(currentPath) || !Directory.Exists(currentPath))
        {
            return;
        }

        txtPath.Text = currentPath;
        lstDirectories.Items.Clear();
        lstFiles.Items.Clear();
        txtTextPreview.Clear();
        currentPreviewFile = "";
        ClearPicture();

        string dirFilter = string.IsNullOrWhiteSpace(txtDirFilter.Text) ? "*" : txtDirFilter.Text;
        string fileFilter = string.IsNullOrWhiteSpace(txtFileFilter.Text) ? "*.*" : txtFileFilter.Text;

        try
        {
            foreach (var dir in Directory.GetDirectories(currentPath, dirFilter))
            {
                lstDirectories.Items.Add(new FileSystemItem(dir, true));
            }
        }
        catch (UnauthorizedAccessException)
        {
            txtProperties.Text = "Немає доступу до частини каталогів.";
        }

        try
        {
            foreach (var file in Directory.GetFiles(currentPath, fileFilter))
            {
                lstFiles.Items.Add(new FileSystemItem(file, false));
            }
        }
        catch (UnauthorizedAccessException)
        {
            txtProperties.Text += Environment.NewLine + "Немає доступу до частини файлів.";
        }
    }

    private void OpenCurrentPath()
    {
        if (Directory.Exists(txtPath.Text))
        {
            currentPath = txtPath.Text;
            RefreshLists();
        }
    }

    private void GoUp()
    {
        var parent = Directory.GetParent(currentPath);
        if (parent != null)
        {
            currentPath = parent.FullName;
            RefreshLists();
        }
    }

    private void OpenSelectedDirectory()
    {
        if (lstDirectories.SelectedItem is FileSystemItem item)
        {
            currentPath = item.FullPath;
            RefreshLists();
        }
    }

    private void ShowDriveInfo(string driveName)
    {
        var drive = new DriveInfo(driveName);
        var text = "Інформація про диск" + Environment.NewLine;
        text += $"Назва: {drive.Name}" + Environment.NewLine;
        text += $"Тип: {drive.DriveType}" + Environment.NewLine;
        text += $"Готовий: {drive.IsReady}" + Environment.NewLine;

        if (drive.IsReady)
        {
            text += $"Файлова система: {drive.DriveFormat}" + Environment.NewLine;
            text += $"Мітка тому: {drive.VolumeLabel}" + Environment.NewLine;
            text += $"Розмір: {FormatSize(drive.TotalSize)}" + Environment.NewLine;
            text += $"Вільно: {FormatSize(drive.TotalFreeSpace)}" + Environment.NewLine;
        }

        txtProperties.Text = text;
    }

    private void ShowSelectedDirectoryInfo()
    {
        if (lstDirectories.SelectedItem is not FileSystemItem item)
        {
            return;
        }

        lstFiles.ClearSelected();
        var dir = new DirectoryInfo(item.FullPath);
        txtProperties.Text =
            "Інформація про каталог" + Environment.NewLine +
            $"Назва: {dir.Name}" + Environment.NewLine +
            $"Повний шлях: {dir.FullName}" + Environment.NewLine +
            $"Створено: {dir.CreationTime}" + Environment.NewLine +
            $"Змінено: {dir.LastWriteTime}" + Environment.NewLine +
            $"Атрибути: {dir.Attributes}";
        LoadAttributes(dir.Attributes);
    }

    private void ShowSelectedFileInfo()
    {
        if (lstFiles.SelectedItem is not FileSystemItem item)
        {
            return;
        }

        lstDirectories.ClearSelected();
        var file = new FileInfo(item.FullPath);
        txtProperties.Text =
            "Інформація про файл" + Environment.NewLine +
            $"Назва: {file.Name}" + Environment.NewLine +
            $"Повний шлях: {file.FullName}" + Environment.NewLine +
            $"Розширення: {file.Extension}" + Environment.NewLine +
            $"Розмір: {FormatSize(file.Length)}" + Environment.NewLine +
            $"Створено: {file.CreationTime}" + Environment.NewLine +
            $"Змінено: {file.LastWriteTime}" + Environment.NewLine +
            $"Атрибути: {file.Attributes}";
        LoadAttributes(file.Attributes);
        PreviewSelectedFile();
    }

    private void PreviewSelectedFile()
    {
        if (lstFiles.SelectedItem is not FileSystemItem item)
        {
            return;
        }

        string ext = Path.GetExtension(item.FullPath).ToLowerInvariant();
        currentPreviewFile = item.FullPath;
        txtTextPreview.Clear();
        ClearPicture();

        if (ext is ".txt" or ".cs" or ".json" or ".xml" or ".html" or ".css" or ".js" or ".log")
        {
            txtTextPreview.Text = File.ReadAllText(item.FullPath);
        }
        else if (ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif")
        {
            using var temp = Image.FromFile(item.FullPath);
            picturePreview.Image = new Bitmap(temp);
        }
    }

    private void CreateDirectoryAction()
    {
        string name = Prompt.Show("Назва нового каталогу:", "Створення каталогу");
        if (string.IsNullOrWhiteSpace(name)) return;

        Directory.CreateDirectory(Path.Combine(currentPath, name));
        RefreshLists();
    }

    private void CopyDirectoryAction()
    {
        var item = GetSelectedDirectory();
        if (item == null) return;

        using var dialog = new FolderBrowserDialog { Description = "Куди копіювати каталог?" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        string target = Path.Combine(dialog.SelectedPath, Path.GetFileName(item.FullPath));
        CopyDirectory(item.FullPath, target);
        RefreshLists();
        MessageBox.Show("Каталог скопійовано.");
    }

    private void MoveDirectoryAction()
    {
        var item = GetSelectedDirectory();
        if (item == null) return;

        using var dialog = new FolderBrowserDialog { Description = "Куди перенести каталог?" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        string target = Path.Combine(dialog.SelectedPath, Path.GetFileName(item.FullPath));
        Directory.Move(item.FullPath, target);
        RefreshLists();
    }

    private void DeleteDirectoryAction()
    {
        var item = GetSelectedDirectory();
        if (item == null) return;

        if (MessageBox.Show("Видалити каталог з усім вмістом?", "Підтвердження", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            Directory.Delete(item.FullPath, true);
            RefreshLists();
        }
    }

    private void CreateFileAction()
    {
        string name = Prompt.Show("Назва нового файлу:", "Створення файлу");
        if (string.IsNullOrWhiteSpace(name)) return;

        string path = Path.Combine(currentPath, name);
        File.WriteAllText(path, "");
        RefreshLists();
    }

    private void CopyFileAction()
    {
        var item = GetSelectedFile();
        if (item == null) return;

        using var dialog = new SaveFileDialog
        {
            FileName = Path.GetFileName(item.FullPath),
            Filter = "Усі файли (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        File.Copy(item.FullPath, dialog.FileName, true);
        RefreshLists();
    }

    private void MoveFileAction()
    {
        var item = GetSelectedFile();
        if (item == null) return;

        using var dialog = new SaveFileDialog
        {
            FileName = Path.GetFileName(item.FullPath),
            Filter = "Усі файли (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        File.Move(item.FullPath, dialog.FileName, true);
        RefreshLists();
    }

    private void DeleteFileAction()
    {
        var item = GetSelectedFile();
        if (item == null) return;

        if (MessageBox.Show("Видалити файл?", "Підтвердження", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            File.Delete(item.FullPath);
            RefreshLists();
        }
    }

    private void ApplyAttributesAction()
    {
        string path = GetSelectedPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            MessageBox.Show("Оберіть файл або каталог.");
            return;
        }

        var attrs = FileAttributes.Normal;
        if (chkReadOnly.Checked) attrs |= FileAttributes.ReadOnly;
        if (chkHidden.Checked) attrs |= FileAttributes.Hidden;
        if (chkArchive.Checked) attrs |= FileAttributes.Archive;
        if (chkSystem.Checked) attrs |= FileAttributes.System;

        File.SetAttributes(path, attrs);
        RefreshLists();
    }

    private void SaveTextFileAction()
    {
        if (string.IsNullOrWhiteSpace(currentPreviewFile))
        {
            MessageBox.Show("Спочатку відкрийте текстовий файл.");
            return;
        }

        File.WriteAllText(currentPreviewFile, txtTextPreview.Text);
        MessageBox.Show("Текстовий файл збережено.");
        RefreshLists();
    }

    private void ZipSelectedAction()
    {
        string path = GetSelectedPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            MessageBox.Show("Оберіть файл або каталог.");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            FileName = Path.GetFileName(path) + ".zip",
            Filter = "ZIP archive (*.zip)|*.zip"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        if (Directory.Exists(path))
        {
            if (File.Exists(dialog.FileName)) File.Delete(dialog.FileName);
            ZipFile.CreateFromDirectory(path, dialog.FileName);
        }
        else
        {
            if (File.Exists(dialog.FileName)) File.Delete(dialog.FileName);
            using var archive = ZipFile.Open(dialog.FileName, ZipArchiveMode.Create);
            archive.CreateEntryFromFile(path, Path.GetFileName(path));
        }

        MessageBox.Show("ZIP-архів створено.");
    }

    private void ExtractZipAction()
    {
        var item = GetSelectedFile();
        if (item == null || Path.GetExtension(item.FullPath).ToLowerInvariant() != ".zip")
        {
            MessageBox.Show("Оберіть ZIP-файл.");
            return;
        }

        using var dialog = new FolderBrowserDialog { Description = "Куди розпакувати ZIP?" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        ZipFile.ExtractToDirectory(item.FullPath, dialog.SelectedPath, true);
        MessageBox.Show("ZIP-архів розпаковано.");
        RefreshLists();
    }

    private FileSystemItem GetSelectedDirectory()
    {
        if (lstDirectories.SelectedItem is FileSystemItem item)
        {
            return item;
        }

        MessageBox.Show("Оберіть каталог.");
        return null;
    }

    private FileSystemItem GetSelectedFile()
    {
        if (lstFiles.SelectedItem is FileSystemItem item)
        {
            return item;
        }

        MessageBox.Show("Оберіть файл.");
        return null;
    }

    private string GetSelectedPath()
    {
        if (lstDirectories.SelectedItem is FileSystemItem dir) return dir.FullPath;
        if (lstFiles.SelectedItem is FileSystemItem file) return file.FullPath;
        return "";
    }

    private void LoadAttributes(FileAttributes attrs)
    {
        chkReadOnly.Checked = attrs.HasFlag(FileAttributes.ReadOnly);
        chkHidden.Checked = attrs.HasFlag(FileAttributes.Hidden);
        chkArchive.Checked = attrs.HasFlag(FileAttributes.Archive);
        chkSystem.Checked = attrs.HasFlag(FileAttributes.System);
    }

    private void ClearPicture()
    {
        if (picturePreview.Image != null)
        {
            var img = picturePreview.Image;
            picturePreview.Image = null;
            img.Dispose();
        }
    }

    private static void CopyDirectory(string sourceDir, string destinationDir)
    {
        Directory.CreateDirectory(destinationDir);

        foreach (string file in Directory.GetFiles(sourceDir))
        {
            string targetFile = Path.Combine(destinationDir, Path.GetFileName(file));
            File.Copy(file, targetFile, true);
        }

        foreach (string dir in Directory.GetDirectories(sourceDir))
        {
            string targetDir = Path.Combine(destinationDir, Path.GetFileName(dir));
            CopyDirectory(dir, targetDir);
        }
    }

    private static string FormatSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double size = bytes;
        int unit = 0;

        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return $"{size:0.##} {units[unit]}";
    }

    private sealed class FileSystemItem
    {
        public string FullPath { get; }
        public bool IsDirectory { get; }

        public FileSystemItem(string fullPath, bool isDirectory)
        {
            FullPath = fullPath;
            IsDirectory = isDirectory;
        }

        public override string ToString()
        {
            return Path.GetFileName(FullPath.TrimEnd(Path.DirectorySeparatorChar));
        }
    }

    private static class Prompt
    {
        public static string Show(string text, string caption)
        {
            using var form = new Form
            {
                Width = 420,
                Height = 150,
                Text = caption,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var label = new Label { Left = 12, Top = 15, Text = text, AutoSize = true };
            var input = new TextBox { Left = 12, Top = 42, Width = 380 };
            var ok = new Button { Text = "OK", Left = 220, Width = 80, Top = 78, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Скасувати", Left = 310, Width = 80, Top = 78, DialogResult = DialogResult.Cancel };

            form.Controls.Add(label);
            form.Controls.Add(input);
            form.Controls.Add(ok);
            form.Controls.Add(cancel);
            form.AcceptButton = ok;
            form.CancelButton = cancel;

            return form.ShowDialog() == DialogResult.OK ? input.Text : "";
        }
    }
}
