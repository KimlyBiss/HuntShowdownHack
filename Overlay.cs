using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Numerics;
using System.Windows.Forms;

namespace HuntEspPrototype;

public sealed class EspOverlay : Form
{
    private readonly IEntityProvider provider;
    private readonly System.Windows.Forms.Timer updateTimer;
    private readonly Dictionary<int, PointF> cachedPositions = new();
    private readonly object lockObject = new();

    private bool enabled = true;
    private bool showSkeleton = true;
    private bool showBoxes = true;
    private bool showNames = true;
    private bool showHealth = true;
    private bool showDistance = true;
    private bool showBones = false;

    // Кэшируем ресурсы для производительности
    private static readonly Font NameFont = new("Segoe UI", 9, FontStyle.Bold);
    private static readonly Font DistanceFont = new("Segoe UI", 8, FontStyle.Regular);
    private static readonly Font UiFont = new("Segoe UI", 10, FontStyle.Bold);
    private static readonly Pen BoxEnemyPen = new(Color.Red, 2);
    private static readonly Pen BoxFriendPen = new(Color.Lime, 2);
    private static readonly Pen BoxNeutralPen = new(Color.Yellow, 2);
    private static readonly Pen SkeletonPen = new(Color.Cyan, 1.5f);
    private static readonly Pen BonePen = new(Color.Orange, 2);
    private static readonly Brush WhiteBrush = new SolidBrush(Color.White);
    private static readonly Brush UiBrush = new SolidBrush(Color.White);
    private static readonly Brush HealthBgBrush = new SolidBrush(Color.DarkRed);
    private static readonly Brush HealthFgBrush = new SolidBrush(Color.Lime);
    private static readonly Brush HealthWarningBrush = new SolidBrush(Color.Orange);
    private static readonly Brush HealthDangerBrush = new SolidBrush(Color.Red);

    private GameCamera lastCamera;
    private Size lastScreenSize;
    private DateTime lastUpdate = DateTime.Now;

    public EspOverlay(IEntityProvider provider)
    {
        this.provider = provider ?? throw new ArgumentNullException(nameof(provider));

        // Настройка формы
        InitializeForm();

        // Настройка таймера обновления
        updateTimer = new System.Windows.Forms.Timer
        {
            Interval = 16
        };
        updateTimer.Tick += OnUpdateTick;
        updateTimer.Start();

        // Настройка клавиш управления
        KeyDown += OnKeyDown;

        // Предотвращаем мерцание
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.DoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
    }

    private void InitializeForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Color.Black;
        TransparencyKey = Color.Black;
        DoubleBuffered = true;
        KeyPreview = true;
    }

    private void OnUpdateTick(object? sender, EventArgs e)
    {
        try
        {
            lock (lockObject)
            {
                lastCamera = provider.GetCamera();
                lastScreenSize = ClientSize;

                var entities = provider.GetEntities();
                cachedPositions.Clear();

                foreach (var entity in entities)
                {
                    if (!entity.IsAlive)
                        continue;

                    if (WorldToScreen.Project(
                        entity.Position,
                        lastCamera,
                        lastScreenSize,
                        out PointF screenPos))
                    {
                        cachedPositions[entity.Id] = screenPos;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Update error: {ex.Message}");
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (!enabled)
        {
            DrawDisabledOverlay(e.Graphics);
            return;
        }

        try
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

            lock (lockObject)
            {
                var entities = provider.GetEntities();
                var drawList = new List<(GameEntity entity, PointF screenPos, float distance, float scale)>();

                foreach (var entity in entities)
                {
                    if (!entity.IsAlive)
                        continue;

                    if (!cachedPositions.TryGetValue(entity.Id, out PointF screenPos))
                        continue;

                    float distance = Vector3.Distance(lastCamera.Position, entity.Position);
                    float scale = Math.Clamp(100f / Math.Max(distance, 1f), 0.2f, 2.5f);

                    if (distance > 500f)
                        continue;

                    drawList.Add((entity, screenPos, distance, scale));
                }

                drawList.Sort((a, b) => b.distance.CompareTo(a.distance));

                foreach (var (entity, screenPos, distance, scale) in drawList)
                {
                    DrawEntity(e.Graphics, entity, screenPos, distance, scale);
                }

                DrawUI(e.Graphics);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Paint error: {ex.Message}");
        }
    }

    private void DrawEntity(Graphics g, GameEntity entity, PointF screenPos, float distance, float scale)
    {
        Color boxColor = GetEntityColor(entity);
        Color nameColor = entity.IsEnemy ? Color.Red : entity.IsPlayer ? Color.Lime : Color.Yellow;

        float baseWidth = 50f;
        float baseHeight = 110f;

        float width = baseWidth * scale;
        float height = baseHeight * scale;

        width = Math.Max(width, 20f);
        height = Math.Max(height, 40f);

        float x = screenPos.X - width / 2;
        float y = screenPos.Y - height;

        if (showBoxes)
        {
            using var boxPen = new Pen(boxColor, Math.Max(1.5f, 2f * scale));
            g.DrawRectangle(boxPen, x, y, width, height);

            using var glowPen = new Pen(Color.FromArgb(30, boxColor), Math.Max(3f, 4f * scale));
            g.DrawRectangle(glowPen, x - 2, y - 2, width + 4, height + 4);
        }

        if (showSkeleton)
        {
            DrawSkeleton(g, screenPos, width, height, scale);
        }

        if (showBones && entity.Bones.Count > 0)
        {
            DrawBones(g, entity, screenPos, scale);
        }

        if (showNames && !string.IsNullOrEmpty(entity.Name))
        {
            using var nameBrush = new SolidBrush(nameColor);
            string name = entity.Name.Length > 20 ? entity.Name[..20] + "..." : entity.Name;
            using var nameFont = new Font("Segoe UI", Math.Max(8, 10 * scale), FontStyle.Bold);
            SizeF nameSize = g.MeasureString(name, nameFont);
            
            using var bgBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
            g.FillRectangle(
                bgBrush,
                screenPos.X - nameSize.Width / 2 - 4,
                y - nameSize.Height - 4,
                nameSize.Width + 8,
                nameSize.Height + 4);
            
            g.DrawString(name, nameFont, nameBrush, screenPos.X - nameSize.Width / 2, y - nameSize.Height - 2);
        }

        if (showNames && string.IsNullOrEmpty(entity.Name) && !string.IsNullOrEmpty(entity.ClassName))
        {
            using var classBrush = new SolidBrush(Color.Gray);
            string className = entity.ClassName.Length > 15 ? entity.ClassName[..15] + "..." : entity.ClassName;
            using var classFont = new Font("Segoe UI", Math.Max(7, 9 * scale), FontStyle.Regular);
            SizeF classSize = g.MeasureString(className, classFont);
            
            using var bgBrush = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
            g.FillRectangle(
                bgBrush,
                screenPos.X - classSize.Width / 2 - 3,
                y - classSize.Height - 3,
                classSize.Width + 6,
                classSize.Height + 3);
            
            g.DrawString(className, classFont, classBrush, screenPos.X - classSize.Width / 2, y - classSize.Height - 1);
        }

        if (showDistance)
        {
            string distText = $"{distance:F0}m";
            using var distFont = new Font("Segoe UI", Math.Max(7, 8 * scale), FontStyle.Regular);
            using var distBrush = new SolidBrush(Color.White);
            SizeF distSize = g.MeasureString(distText, distFont);
            
            using var bgBrush = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
            g.FillRectangle(
                bgBrush,
                screenPos.X - distSize.Width / 2 - 3,
                y + height + 2,
                distSize.Width + 6,
                distSize.Height + 2);
            
            g.DrawString(distText, distFont, distBrush, screenPos.X - distSize.Width / 2, y + height + 3);
        }

        if (showHealth && entity.Health > 0)
        {
            DrawHealthBar(g, x, y, height, entity.Health);
        }
    }

    private Color GetEntityColor(GameEntity entity)
    {
        if (entity.IsEnemy && !entity.IsPlayer)
            return Color.Red;
        if (entity.IsPlayer && !entity.IsEnemy)
            return Color.Lime;
        if (entity.IsEnemy && entity.IsPlayer)
            return Color.Orange;
        return Color.Yellow;
    }

    private void DrawHealthBar(Graphics g, float x, float y, float height, float health)
    {
        float normalized = Math.Clamp(health / 100f, 0f, 1f);
        float barX = x - 6;
        float barWidth = 4;
        float barHeight = height;

        using var bgBrush = new SolidBrush(Color.FromArgb(80, 255, 0, 0));
        g.FillRectangle(bgBrush, barX - 1, y, barWidth + 2, barHeight);

        float healthHeight = barHeight * normalized;
        if (healthHeight > 0)
        {
            Color healthColor = normalized > 0.6f ? Color.Lime :
                                normalized > 0.3f ? Color.Orange : Color.Red;
            
            using var healthBrushLocal = new SolidBrush(healthColor); // Переименовали в healthBrushLocal
            g.FillRectangle(
                healthBrushLocal,
                barX,
                y + barHeight - healthHeight,
                barWidth,
                healthHeight);
        }

        string healthText = $"{health:F0}%";
        using var healthFont = new Font("Segoe UI", 7, FontStyle.Bold);
        using var healthBrush = new SolidBrush(Color.White);
        SizeF healthSize = g.MeasureString(healthText, healthFont);
        
        using var bgBrushLocal = new SolidBrush(Color.FromArgb(150, 0, 0, 0)); // Переименовали в bgBrushLocal
        g.FillRectangle(
            bgBrushLocal,
            barX - healthSize.Width / 2 + barWidth / 2 - 2,
            y - healthSize.Height - 2,
            healthSize.Width + 4,
            healthSize.Height + 2);
        
        g.DrawString(healthText, healthFont, healthBrush, barX - healthSize.Width / 2 + barWidth / 2, y - healthSize.Height - 1);
    }

    private void DrawSkeleton(Graphics g, PointF screenPos, float width, float height, float scale)
    {
        float centerX = screenPos.X;
        float y = screenPos.Y - height;

        using var pen = new Pen(Color.Cyan, Math.Max(1f, 1.5f * scale));

        float headSize = Math.Max(6, 10 * scale);
        float headY = y + height * 0.10f;
        float neckY = y + height * 0.22f;
        float chestY = y + height * 0.40f;
        float hipY = y + height * 0.60f;
        float kneeY = y + height * 0.80f;
        float footY = y + height * 0.98f;

        float shoulderOffset = width * 0.28f;
        float handOffset = width * 0.40f;
        float legOffset = width * 0.16f;
        float footOffset = width * 0.20f;

        g.DrawEllipse(pen, centerX - headSize / 2, headY - headSize / 2, headSize, headSize);
        g.DrawLine(pen, centerX, headY + headSize / 2, centerX, neckY);
        g.DrawLine(pen, centerX, neckY, centerX, chestY);
        g.DrawLine(pen, centerX, chestY, centerX, hipY);
        g.DrawLine(pen, centerX, neckY, centerX - shoulderOffset, chestY);
        g.DrawLine(pen, centerX - shoulderOffset, chestY, centerX - handOffset, chestY + height * 0.20f);
        g.DrawLine(pen, centerX, neckY, centerX + shoulderOffset, chestY);
        g.DrawLine(pen, centerX + shoulderOffset, chestY, centerX + handOffset, chestY + height * 0.20f);
        g.DrawLine(pen, centerX, hipY, centerX - legOffset, kneeY);
        g.DrawLine(pen, centerX - legOffset, kneeY, centerX - footOffset, footY);
        g.DrawLine(pen, centerX, hipY, centerX + legOffset, kneeY);
        g.DrawLine(pen, centerX + legOffset, kneeY, centerX + footOffset, footY);
    }

    private void DrawBones(Graphics g, GameEntity entity, PointF screenPos, float scale)
    {
        using var dotBrush = new SolidBrush(Color.Red);

        foreach (var bone in entity.Bones)
        {
            if (WorldToScreen.Project(
                bone,
                lastCamera,
                lastScreenSize,
                out PointF bonePos))
            {
                float boneSize = Math.Max(3, 5 * scale);
                g.FillEllipse(dotBrush, bonePos.X - boneSize / 2, bonePos.Y - boneSize / 2, boneSize, boneSize);
            }
        }
    }

    private void DrawUI(Graphics g)
    {
        int yPos = 10;
        int lineHeight = 22;

        using var bgBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
        using var textBrush = new SolidBrush(Color.White);
        using var statusBrush = new SolidBrush(enabled ? Color.Lime : Color.Red);

        string statusText = enabled ? "ON" : "OFF";

        g.FillRectangle(bgBrush, 5, 5, 260, 25 + 8 * lineHeight);

        g.DrawString($"ESP: ", UiFont, textBrush, 10, yPos);
        g.DrawString(statusText, UiFont, statusBrush, 65, yPos);
        yPos += lineHeight;

        g.DrawString("F1: Toggle ESP", UiFont, textBrush, 10, yPos);
        yPos += lineHeight;
        g.DrawString("F2: Toggle Boxes", UiFont, textBrush, 10, yPos);
        yPos += lineHeight;
        g.DrawString("F3: Toggle Names", UiFont, textBrush, 10, yPos);
        yPos += lineHeight;
        g.DrawString("F4: Toggle Health", UiFont, textBrush, 10, yPos);
        yPos += lineHeight;
        g.DrawString("F5: Toggle Distance", UiFont, textBrush, 10, yPos);
        yPos += lineHeight;
        g.DrawString("F6: Toggle Skeleton", UiFont, textBrush, 10, yPos);
        yPos += lineHeight;
        g.DrawString("F7: Toggle Bones", UiFont, textBrush, 10, yPos);
        yPos += lineHeight;
        g.DrawString("END: Exit", UiFont, textBrush, 10, yPos);

        var fps = (int)(1.0 / (DateTime.Now - lastUpdate).TotalSeconds);
        lastUpdate = DateTime.Now;
        
        g.DrawString($"FPS: {fps}", UiFont, textBrush, 10, ClientSize.Height - 30);
    }

    private void DrawDisabledOverlay(Graphics g)
    {
        using var font = new Font("Segoe UI", 24, FontStyle.Bold);
        using var brush = new SolidBrush(Color.FromArgb(100, Color.Red));
        using var bgBrush = new SolidBrush(Color.FromArgb(50, 0, 0, 0));

        string text = "ESP DISABLED";
        SizeF size = g.MeasureString(text, font);
        float x = (ClientSize.Width - size.Width) / 2;
        float y = (ClientSize.Height - size.Height) / 2;

        g.FillRectangle(bgBrush, x - 20, y - 20, size.Width + 40, size.Height + 40);
        g.DrawString(text, font, brush, x, y);

        using var infoFont = new Font("Segoe UI", 12, FontStyle.Regular);
        using var infoBrush = new SolidBrush(Color.Gray);
        string info = "Press F1 to enable";
        SizeF infoSize = g.MeasureString(info, infoFont);
        g.DrawString(info, infoFont, infoBrush, (ClientSize.Width - infoSize.Width) / 2, y + size.Height + 20);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.F1:
                enabled = !enabled;
                Invalidate();
                break;
            case Keys.F2:
                showBoxes = !showBoxes;
                Invalidate();
                break;
            case Keys.F3:
                showNames = !showNames;
                Invalidate();
                break;
            case Keys.F4:
                showHealth = !showHealth;
                Invalidate();
                break;
            case Keys.F5:
                showDistance = !showDistance;
                Invalidate();
                break;
            case Keys.F6:
                showSkeleton = !showSkeleton;
                Invalidate();
                break;
            case Keys.F7:
                showBones = !showBones;
                Invalidate();
                break;
            case Keys.End:
                Application.Exit();
                break;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        updateTimer.Stop();
        updateTimer.Dispose();

        if (provider is IDisposable disposable)
        {
            disposable.Dispose();
        }

        base.OnFormClosing(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        lastScreenSize = ClientSize;
        Invalidate();
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_ERASEBKGND = 0x0014;
        if (m.Msg == WM_ERASEBKGND)
        {
            m.Result = (IntPtr)1;
            return;
        }
        base.WndProc(ref m);
    }
}