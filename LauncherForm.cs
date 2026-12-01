using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace GameDiscLauncher;

internal sealed class LauncherForm : Form
{
    private readonly LauncherConfiguration _configuration;
    private readonly string _rootDirectory;
    private readonly Label _statusLabel;
    private readonly Panel _optionsPanel;
    private readonly FlowLayoutPanel _buttonStack;
    private readonly Color _buttonsColor;
    private readonly int _buttonsOpacity;
    private readonly Font _buttonsFont;
    private readonly int _buttonsBorderSize;
    private readonly Color _buttonsBorderColor;
    private Button? _hoveredButton;

    public LauncherForm(LauncherConfiguration configuration)
    {
        _configuration = configuration;
        _rootDirectory = AppContext.BaseDirectory;

        Text = configuration.DisplayName;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = true;
        ClientSize = new Size(600, 480);
        BackColor = ParseColor(configuration.BackgroundColor, "backgroundColor");
        LoadBackgroundImage(configuration.BackgroundImage);
        if (BackgroundImage is not null)
        {
            ClientSize = BackgroundImage.Size;
        }

        BackgroundImageLayout = ImageLayout.None;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        var buttonBackground = ParseButtonBackground(configuration);
        _buttonsColor = buttonBackground.Color;
        _buttonsOpacity = buttonBackground.Opacity;
        _buttonsFont = ParseButtonsFont(configuration);
        var buttonBorder = ParseButtonBorder(configuration);
        _buttonsBorderSize = buttonBorder.Size;
        _buttonsBorderColor = buttonBorder.Color;

        if (configuration.TitleEnabled)
        {
            var titleBackground = ParseTitleBackground(configuration);
            var title = new TitleLabel(titleBackground.Color, titleBackground.Opacity)
            {
                Text = configuration.DisplayName,
                Dock = DockStyle.Top,
                Height = 110,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = ParseTitleFont(configuration),
                BackColor = Color.Transparent,
                ForeColor = Color.White
            };
            Controls.Add(title);
        }
        _statusLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            BackColor = Color.Transparent,
            ForeColor = Color.Gainsboro
        };
        _optionsPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = Padding.Empty,
            BackColor = Color.Transparent
        };
        _buttonStack = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = ParseButtonOrder(configuration),
            WrapContents = false,
            Anchor = AnchorStyles.None,
            Margin = Padding.Empty,
            BackColor = Color.Transparent
        };
        _optionsPanel.Controls.Add(_buttonStack);
        _optionsPanel.Resize += (_, _) => PositionButtonStack();
        _buttonStack.Layout += (_, _) => PositionButtonStack();

        Controls.Add(_optionsPanel);
        Controls.Add(_statusLabel);
        RefreshOptions();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (Control control in _buttonStack.Controls)
            {
                if (control is Button button)
                {
                    button.BackgroundImage?.Dispose();
                    button.BackgroundImage = null;
                }
            }

            BackgroundImage?.Dispose();
            BackgroundImage = null;
            _buttonsFont.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (BackgroundImage is not null)
        {
            DrawCoveredBackground(
                e.Graphics,
                BackgroundImage,
                ClientSize,
                new Rectangle(Point.Empty, ClientSize));
        }
        else
        {
            using var brush = new SolidBrush(BackColor);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }
    }

    private void LoadBackgroundImage(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var imagePath = _configuration.ResolveDiscPath(_rootDirectory, relativePath);
        if (!File.Exists(imagePath))
        {
            return;
        }

        using var source = Image.FromFile(imagePath);
        BackgroundImage = new Bitmap(source);
    }

    private static void DrawCoveredBackground(
        Graphics graphics,
        Image image,
        Size formSize,
        Rectangle targetBounds)
    {
        var scale = Math.Max(
            (double)formSize.Width / image.Width,
            (double)formSize.Height / image.Height);
        var drawnWidth = image.Width * scale;
        var drawnHeight = image.Height * scale;
        var drawnX = (formSize.Width - drawnWidth) / 2d;
        var drawnY = (formSize.Height - drawnHeight) / 2d;
        var drawnBounds = new Rectangle(
            (int)Math.Round(drawnX),
            (int)Math.Round(drawnY),
            (int)Math.Round(drawnWidth),
            (int)Math.Round(drawnHeight));

        var visibleBounds = Rectangle.Intersect(drawnBounds, targetBounds);
        if (visibleBounds.IsEmpty)
        {
            return;
        }

        var sourceX = (visibleBounds.Left - drawnBounds.Left) / scale;
        var sourceY = (visibleBounds.Top - drawnBounds.Top) / scale;
        var sourceWidth = visibleBounds.Width / scale;
        var sourceHeight = visibleBounds.Height / scale;
        var destination = new Rectangle(
            visibleBounds.Left - targetBounds.Left,
            visibleBounds.Top - targetBounds.Top,
            visibleBounds.Width,
            visibleBounds.Height);

        graphics.DrawImage(
            image,
            destination,
            (float)sourceX,
            (float)sourceY,
            (float)sourceWidth,
            (float)sourceHeight,
            GraphicsUnit.Pixel);
    }

    private static Color ParseColor(string value, string settingName)
    {
        if (string.IsNullOrWhiteSpace(value)
            || value.Length != 7
            || value[0] != '#'
            || !int.TryParse(value.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
        {
            throw new InvalidDataException($"{settingName} debe tener formato hexadecimal #RRGGBB.");
        }

        return Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
    }

    private static (Color Color, int Opacity) ParseTitleBackground(LauncherConfiguration configuration)
    {
        var opacity = configuration.TitleBackgroundOpacity;
        if (opacity < 0 || opacity > 100)
        {
            throw new InvalidDataException("titleBackgroundOpacity debe estar entre 0 y 100.");
        }

        var color = ParseColor(configuration.TitleBackgroundColor, "titleBackgroundColor");
        return (color, opacity);
    }

    private static Font ParseTitleFont(LauncherConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.TitleFont))
        {
            throw new InvalidDataException("titleFont no puede estar vacío.");
        }
        if (configuration.TitleFontSize <= 0 || configuration.TitleFontSize > 200)
        {
            throw new InvalidDataException("titleFontSize debe estar entre 0 y 200.");
        }

        try
        {
            return new Font(configuration.TitleFont.Trim(), configuration.TitleFontSize, FontStyle.Bold);
        }
        catch (Exception exception) when (
            exception is ArgumentException
            || exception is ArgumentOutOfRangeException)
        {
            throw new InvalidDataException(
                $"titleFont contiene una fuente no válida: {configuration.TitleFont}",
                exception);
        }
    }

    private static (Color Color, int Opacity) ParseButtonBackground(LauncherConfiguration configuration)
    {
        var opacity = configuration.ButtonsOpacity;
        if (opacity < 0 || opacity > 100)
        {
            throw new InvalidDataException("buttonsOpacity debe estar entre 0 y 100.");
        }

        var color = ParseColor(configuration.ButtonsColor, "buttonsColor");
        return (color, opacity);
    }

    private static Font ParseButtonsFont(LauncherConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.ButtonsFont))
        {
            throw new InvalidDataException("buttonsFont no puede estar vacío.");
        }
        if (configuration.ButtonsFontSize <= 0 || configuration.ButtonsFontSize > 200)
        {
            throw new InvalidDataException("buttonsFontSize debe estar entre 0 y 200.");
        }

        try
        {
            return new Font(configuration.ButtonsFont.Trim(), configuration.ButtonsFontSize);
        }
        catch (Exception exception) when (
            exception is ArgumentException
            || exception is ArgumentOutOfRangeException)
        {
            throw new InvalidDataException(
                $"buttonsFont contiene una fuente no válida: {configuration.ButtonsFont}",
                exception);
        }
    }

    private static (int Size, Color Color) ParseButtonBorder(LauncherConfiguration configuration)
    {
        if (configuration.ButtonsBorderSize < 0 || configuration.ButtonsBorderSize > 10)
        {
            throw new InvalidDataException("buttonsBorderSize debe estar entre 0 y 10.");
        }

        var color = ParseColor(configuration.ButtonsBorderColor, "buttonsBorderColor");
        return (configuration.ButtonsBorderSize, color);
    }

    private static FlowDirection ParseButtonOrder(LauncherConfiguration configuration)
    {
        if (configuration.ButtonsVPos < 0 || configuration.ButtonsVPos > 100)
        {
            throw new InvalidDataException("buttonsVPos debe estar entre 0 y 100.");
        }

        if (configuration.ButtonsHPos < 0 || configuration.ButtonsHPos > 100)
        {
            throw new InvalidDataException("buttonsHPos debe estar entre 0 y 100.");
        }

        return configuration.ButtonsOrder?.Trim().ToLowerInvariant() switch
        {
            "vertical" => FlowDirection.TopDown,
            "horizontal" => FlowDirection.LeftToRight,
            _ => throw new InvalidDataException(
                "buttonsOrder debe ser \"vertical\" u \"horizontal\".")
        };
    }

    private void PositionButtonStack()
    {
        var availableWidth = Math.Max(0, _optionsPanel.ClientSize.Width);
        var availableHeight = Math.Max(0, _optionsPanel.ClientSize.Height);
        var horizontalPercent = Math.Clamp(_configuration.ButtonsHPos, 0, 100);
        var verticalPercent = Math.Clamp(_configuration.ButtonsVPos, 0, 100);
        var x = (int)Math.Round(
            (availableWidth - _buttonStack.Width) * horizontalPercent / 100d,
            MidpointRounding.AwayFromZero);
        var y = (int)Math.Round(
            (availableHeight - _buttonStack.Height) * verticalPercent / 100d,
            MidpointRounding.AwayFromZero);

        x = Math.Clamp(x, 0, Math.Max(0, availableWidth - _buttonStack.Width));
        y = Math.Clamp(y, 0, Math.Max(0, availableHeight - _buttonStack.Height));
        if (_buttonStack.Location != new Point(x, y))
        {
            _buttonStack.Location = new Point(x, y);
        }
    }

    private void RefreshOptions()
    {
        _hoveredButton = null;
        foreach (Control control in _buttonStack.Controls)
        {
            if (control is Button button)
            {
                button.BackgroundImage?.Dispose();
                button.BackgroundImage = null;
            }

            control.Dispose();
        }

        _buttonStack.Controls.Clear();
        var installed = _configuration.SimulateInstalled
            ? new InstalledApplication(_rootDirectory, "")
            : Guid.TryParse(_configuration.ApplicationGuid, out _)
                ? InstalledApplicationFinder.Find(_configuration.ApplicationGuid)
                : null;
        var availableGames = new List<(LauncherGame Game, string ExecutablePath)>();
        if (installed is not null)
        {
            foreach (var game in _configuration.Games)
            {
                if (string.IsNullOrWhiteSpace(game.ExecutablePath))
                {
                    continue;
                }

                var executablePath = _configuration.ResolveInstalledGamePath(
                    installed.InstallLocation,
                    game.ExecutablePath);
                if (_configuration.SimulateInstalled || File.Exists(executablePath))
                {
                    availableGames.Add((game, executablePath));
                }
            }
        }

        if (_configuration.SimulateInstalled)
        {
            _statusLabel.Text = "Modo de simulacion: el juego esta instalado.";
            _statusLabel.ForeColor = Color.Orange;
        }
        else if (!Guid.TryParse(_configuration.ApplicationGuid, out _))
        {
            _statusLabel.Text = "Configura applicationGuid en launcher.json.";
            _statusLabel.ForeColor = Color.Orange;
        }
        else
        {
            if (installed is null)
            {
                _statusLabel.Text = "El juego no está instalado.";
                _statusLabel.ForeColor = Color.Gainsboro;
            }
            else if (availableGames.Count == 0)
            {
                _statusLabel.Text = "Instalado, pero no se encontraron los ejecutables configurados.";
                _statusLabel.ForeColor = Color.Orange;
            }
            else
            {
                _statusLabel.Text = "El juego está instalado.";
                _statusLabel.ForeColor = Color.Gainsboro;
            }
        }

        if (installed is null)
        {
            var installerPath = _configuration.ResolveDiscPath(_rootDirectory, _configuration.InstallerPath);
            if (File.Exists(installerPath))
            {
                AddButton("Instalar", async (_, _) => await RunInstallerAsync());
            }
        }
        else
        {
            foreach (var game in availableGames)
            {
                AddButton($"Jugar: {game.Game.Name}", (_, _) =>
                    LaunchGame(game.ExecutablePath, game.Game.GameArguments));
            }
        }

        if (TryGetExtrasDirectory(out var extrasDirectory))
        {
            AddButton("Contenido extra", (_, _) => OpenFolder(extrasDirectory));
        }

        if (installed is not null && !_configuration.SimulateInstalled)
        {
            AddButton("Desinstalar", async (_, _) => await UninstallAsync(installed));
        }

        UpdateButtonBackgrounds();
        PositionButtonStack();
    }

    private void AddButton(string text, EventHandler onClick)
    {
        var buttonMargin = _buttonStack.FlowDirection == FlowDirection.LeftToRight
            ? new Padding(4, 4, 4, 8)
            : new Padding(0, 4, 0, 8);
        var button = new LauncherButton(_buttonsBorderSize, _buttonsBorderColor)
        {
            Text = text,
            Width = 220,
            Height = 42,
            Margin = buttonMargin,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            ForeColor = Color.White,
            Font = _buttonsFont,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.Transparent;
        button.FlatAppearance.MouseDownBackColor = Color.Transparent;
        button.Click += onClick;
        button.MouseEnter += (_, _) =>
        {
            _hoveredButton = button;
            UpdateButtonBackgrounds();
        };
        button.MouseLeave += (_, _) =>
        {
            if (ReferenceEquals(_hoveredButton, button))
            {
                _hoveredButton = null;
                UpdateButtonBackgrounds();
            }
        };
        _buttonStack.Controls.Add(button);
    }

    private void UpdateButtonBackgrounds()
    {
        _buttonStack.PerformLayout();
        _optionsPanel.PerformLayout();
        PerformLayout();

        foreach (Control control in _buttonStack.Controls)
        {
            if (control is not Button button)
            {
                continue;
            }

            UpdateButtonBackground(button);
        }
    }

    private void UpdateButtonBackground(Button button)
    {
        var location = PointToClient(button.PointToScreen(Point.Empty));
        var image = new Bitmap(button.Width, button.Height);
        using (var graphics = Graphics.FromImage(image))
        {
            if (BackgroundImage is not null)
            {
                DrawCoveredBackground(
                    graphics,
                    BackgroundImage,
                    ClientSize,
                    new Rectangle(location.X, location.Y, button.Width, button.Height));
            }
            else
            {
                graphics.Clear(BackColor);
            }

            if (_buttonsOpacity > 0)
            {
                var alpha = (int)Math.Round(_buttonsOpacity * 255 / 100d, MidpointRounding.AwayFromZero);
                using var brush = new SolidBrush(
                    Color.FromArgb(alpha, _buttonsColor.R, _buttonsColor.G, _buttonsColor.B));
                graphics.FillRectangle(brush, 0, 0, image.Width, image.Height);
            }

            if (ReferenceEquals(_hoveredButton, button))
            {
                using var highlightBrush = new SolidBrush(Color.FromArgb(45, Color.White));
                graphics.FillRectangle(highlightBrush, 0, 0, image.Width, image.Height);
            }
        }

        button.BackgroundImage?.Dispose();
        button.BackgroundImage = image;
        button.BackgroundImageLayout = ImageLayout.Stretch;
        button.FlatAppearance.BorderSize = 0;
    }

    private bool TryGetExtrasDirectory(out string path)
    {
        path = "";
        if (string.IsNullOrWhiteSpace(_configuration.ExtrasDirectory))
        {
            return false;
        }

        path = _configuration.ResolveDiscPath(_rootDirectory, _configuration.ExtrasDirectory);
        return Directory.Exists(path);
    }

    private async Task RunInstallerAsync()
    {
        try
        {
            var installerPath = _configuration.ResolveDiscPath(_rootDirectory, _configuration.InstallerPath);
            if (!File.Exists(installerPath))
            {
                throw new FileNotFoundException("No se encontró el instalador configurado.", installerPath);
            }

            var process = Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                Arguments = _configuration.InstallerArguments,
                WorkingDirectory = Path.GetDirectoryName(installerPath)!,
                UseShellExecute = true
            });
            if (process is not null)
            {
                using (process)
                {
                    await process.WaitForExitAsync();
                }
            }

            RefreshOptions();
        }
        catch (Exception exception)
        {
            ShowOperationError("No se pudo iniciar la instalación", exception);
        }
    }

    private void LaunchGame(string executablePath, string arguments)
    {
        try
        {
            if (!File.Exists(executablePath))
            {
                throw new FileNotFoundException("No se encontró el ejecutable del juego.", executablePath);
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = executablePath,
                Arguments = arguments,
                WorkingDirectory = Path.GetDirectoryName(executablePath)!,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            ShowOperationError("No se pudo iniciar el juego", exception);
        }
    }

    private async Task UninstallAsync(InstalledApplication installed)
    {
        if (string.IsNullOrWhiteSpace(installed.UninstallString))
        {
            ShowOperationError(
                "No se pudo desinstalar el juego",
                new InvalidOperationException("La entrada del registro no contiene UninstallString."));
            return;
        }

        try
        {
            var (fileName, arguments) = ParseCommand(installed.UninstallString);
            var process = Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = true
            });
            if (process is not null)
            {
                using (process)
                {
                    await process.WaitForExitAsync();
                }
            }

            RefreshOptions();
        }
        catch (Exception exception)
        {
            ShowOperationError("No se pudo iniciar la desinstalación", exception);
        }
    }

    private static (string FileName, string Arguments) ParseCommand(string command)
    {
        var expandedCommand = Environment.ExpandEnvironmentVariables(command).Trim();
        string fileName;
        string arguments;

        if (expandedCommand.StartsWith('"'))
        {
            var closingQuote = expandedCommand.IndexOf('"', 1);
            if (closingQuote < 0)
            {
                throw new InvalidDataException("UninstallString contiene comillas sin cerrar.");
            }

            fileName = expandedCommand[1..closingQuote];
            arguments = expandedCommand[(closingQuote + 1)..].Trim();
        }
        else
        {
            var executableEnd = expandedCommand.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (executableEnd >= 0)
            {
                executableEnd += 4;
                fileName = expandedCommand[..executableEnd].Trim();
                arguments = expandedCommand[executableEnd..].Trim();
            }
            else
            {
                var separator = expandedCommand.IndexOf(' ');
                fileName = separator < 0 ? expandedCommand : expandedCommand[..separator];
                arguments = separator < 0 ? "" : expandedCommand[(separator + 1)..].Trim();
            }
        }

        if (Path.GetFileNameWithoutExtension(fileName).Equals("msiexec", StringComparison.OrdinalIgnoreCase))
        {
            arguments = Regex.Replace(arguments, @"(?i)(^|\s)/I(?=\s|\{)", "$1/X");
        }

        return (fileName, arguments);
    }

    private static void OpenFolder(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"No se pudo abrir la carpeta de contenido extra.\n\n{exception.Message}",
                "Launcher",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ShowOperationError(string title, Exception exception)
    {
        MessageBox.Show(
            $"{title}.\n\n{exception.Message}",
            _configuration.DisplayName,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    private sealed class TitleLabel : Label
    {
        private readonly Color _overlayColor;
        private readonly int _overlayOpacity;

        public TitleLabel(Color overlayColor, int overlayOpacity)
        {
            _overlayColor = overlayColor;
            _overlayOpacity = overlayOpacity;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var form = FindForm();
            if (form?.BackgroundImage is Image backgroundImage)
            {
                var location = form.PointToClient(PointToScreen(Point.Empty));
                DrawCoveredBackground(
                    e.Graphics,
                    backgroundImage,
                    form.ClientSize,
                    new Rectangle(location.X, location.Y, Width, Height));
            }
            else
            {
                using var backgroundBrush = new SolidBrush(form?.BackColor ?? SystemColors.Control);
                e.Graphics.FillRectangle(backgroundBrush, ClientRectangle);
            }

            if (_overlayOpacity == 0)
            {
                return;
            }

            var alpha = (int)Math.Round(_overlayOpacity * 255 / 100d, MidpointRounding.AwayFromZero);
            using var brush = new SolidBrush(
                Color.FromArgb(alpha, _overlayColor.R, _overlayColor.G, _overlayColor.B));
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }
    }

    private sealed class LauncherButton : Button
    {
        private readonly int _borderSize;
        private readonly Color _borderColor;

        public LauncherButton(int borderSize, Color borderColor)
        {
            _borderSize = borderSize;
            _borderColor = borderColor;
        }

        protected override bool ShowFocusCues => false;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (_borderSize == 0)
            {
                return;
            }

            using var pen = new Pen(_borderColor);
            for (var inset = 0; inset < _borderSize; inset++)
            {
                e.Graphics.DrawRectangle(
                    pen,
                    inset,
                    inset,
                    Width - 1 - inset * 2,
                    Height - 1 - inset * 2);
            }
        }
    }

}
