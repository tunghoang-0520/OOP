using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Pharmacy.WinForms.Common;

public enum StitchIconKind
{
    None = 0,
    Dashboard,
    Sales,
    Inventory,
    Catalog,
    Report,
    Settings,
    Store,
    Search,
    Bell,
    Shield,
    Wallet,
    Medicine,
    Alert,
    Debt,
    Import,
    Dispose,
    Batch,
    Prescription,
    Return,
    Promotion,
    Customer,
    Supplier,
    Logout,
    User,
    Plus,
    Export,
    Refresh
}

public enum StitchButtonVariant
{
    Primary,
    Secondary,
    Danger,
    Mint,
    Nav,
    NavActive,
    IconGhost
}

public enum StitchCardVariant
{
    ElevatedWhite,
    SoftBlueTint,
    MintCallout
}

/// <summary>
/// Vector GDI+ rendering primitives for the Stitch "Clinical Clarity" (PharmCare Pro) design system.
/// </summary>
public static class StitchGraphics
{
    public static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return path;
        }

        float clampedRadius = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f);
        if (clampedRadius <= 0.5f)
        {
            path.AddRectangle(bounds);
            return path;
        }

        float diameter = clampedRadius * 2f;
        var arc = new RectangleF(bounds.Location, new SizeF(diameter, diameter));

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void DrawCardSurface(
        Graphics graphics,
        Rectangle clientBounds,
        Color parentBackground,
        Color fillColor,
        Color borderColor,
        float radius = 10f,
        bool drawShadow = true,
        Color? glowColor = null)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var bgBrush = new SolidBrush(parentBackground))
        {
            graphics.FillRectangle(bgBrush, clientBounds);
        }

        RectangleF cardRect = new(
            clientBounds.X + 1f,
            clientBounds.Y + 1f,
            Math.Max(4f, clientBounds.Width - 3f),
            Math.Max(4f, clientBounds.Height - 4f));

        if (drawShadow && cardRect.Width > 8 && cardRect.Height > 8)
        {
            var shadowRect = new RectangleF(cardRect.X, cardRect.Y + 1.5f, cardRect.Width, cardRect.Height);
            using GraphicsPath shadowPath = CreateRoundedRect(shadowRect, radius);
            using var shadowBrush = new SolidBrush(Color.FromArgb(14, 15, 23, 42));
            graphics.FillPath(shadowBrush, shadowPath);
        }

        using GraphicsPath cardPath = CreateRoundedRect(cardRect, radius);
        using (var fillBrush = new SolidBrush(fillColor))
        {
            graphics.FillPath(fillBrush, cardPath);
        }

        if (glowColor.HasValue)
        {
            GraphicsState state = graphics.Save();
            graphics.SetClip(cardPath);
            using var glowBrush = new SolidBrush(Color.FromArgb(24, glowColor.Value));
            graphics.FillEllipse(glowBrush, cardRect.Right - 64f, cardRect.Top - 28f, 92f, 92f);
            graphics.Restore(state);
        }

        using var borderPen = new Pen(borderColor, 1f);
        graphics.DrawPath(borderPen, cardPath);
    }

    public static void DrawPillBadge(
        Graphics graphics,
        RectangleF bounds,
        string text,
        Font font,
        Color backColor,
        Color textColor,
        Color? borderColor = null,
        Color? dotColor = null)
    {
        if (bounds.Width < 12 || bounds.Height < 12)
        {
            return;
        }

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        float radius = bounds.Height / 2f;
        using GraphicsPath path = CreateRoundedRect(bounds, radius);
        using (var fillBrush = new SolidBrush(backColor))
        {
            graphics.FillPath(fillBrush, path);
        }

        if (borderColor.HasValue)
        {
            using var borderPen = new Pen(borderColor.Value, 1f);
            graphics.DrawPath(borderPen, path);
        }

        float textLeft = bounds.Left + 8f;
        if (dotColor.HasValue)
        {
            float dotSize = 6f;
            float dotY = bounds.Top + (bounds.Height - dotSize) / 2f;
            using var dotBrush = new SolidBrush(dotColor.Value);
            graphics.FillEllipse(dotBrush, bounds.Left + 8f, dotY, dotSize, dotSize);
            textLeft += dotSize + 5f;
        }

        var textRect = Rectangle.Round(new RectangleF(
            dotColor.HasValue ? textLeft : bounds.Left + 4f,
            bounds.Top,
            Math.Max(4f, dotColor.HasValue ? bounds.Right - textLeft - 5f : bounds.Width - 8f),
            bounds.Height));

        TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        flags |= dotColor.HasValue ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
        TextRenderer.DrawText(graphics, text, font, textRect, textColor, flags);
    }

    public static void DrawPharmCareLogo(Graphics graphics, Rectangle bounds)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath tile = CreateRoundedRect(bounds, 9f);
        using (var gradient = new LinearGradientBrush(
            bounds,
            ColorTranslator.FromHtml("#008378"),
            ColorTranslator.FromHtml("#005049"),
            LinearGradientMode.ForwardDiagonal))
        {
            graphics.FillPath(gradient, tile);
        }

        int cx = bounds.X + bounds.Width / 2;
        int cy = bounds.Y + bounds.Height / 2;
        int arm = Math.Max(6, bounds.Width / 3);
        int thick = Math.Max(4, bounds.Width / 6);

        var hBar = new RectangleF(cx - arm, cy - thick / 2f, arm * 2f, thick);
        var vBar = new RectangleF(cx - thick / 2f, cy - arm, thick, arm * 2f);
        using var whiteBrush = new SolidBrush(Color.White);
        graphics.FillRectangle(whiteBrush, hBar);
        graphics.FillRectangle(whiteBrush, vBar);

        var leafDot = new RectangleF(cx + arm - 3f, cy - arm - 1f, 5f, 5f);
        using var mintBrush = new SolidBrush(ColorTranslator.FromHtml("#71F8E4"));
        graphics.FillEllipse(mintBrush, leafDot);
    }

    public static void DrawVectorIcon(Graphics graphics, Rectangle bounds, StitchIconKind kind, Color color)
    {
        if (kind == StitchIconKind.None || bounds.Width < 8 || bounds.Height < 8)
        {
            return;
        }

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float x = bounds.X;
        float y = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;
        float stroke = Math.Max(1.5f, Math.Min(w, h) / 10.5f);
        using var pen = new Pen(color, stroke)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var brush = new SolidBrush(color);

        switch (kind)
        {
            case StitchIconKind.Dashboard:
            {
                float gap = w * 0.12f;
                float cell = (w - gap) / 2f;
                DrawRoundedStroke(graphics, pen, new RectangleF(x, y, cell, cell * 1.1f), 2.5f);
                DrawRoundedStroke(graphics, pen, new RectangleF(x + cell + gap, y, cell, cell * 0.72f), 2.5f);
                DrawRoundedStroke(graphics, pen, new RectangleF(x, y + cell * 1.1f + gap, cell, h - cell * 1.1f - gap), 2.5f);
                DrawRoundedStroke(graphics, pen, new RectangleF(x + cell + gap, y + cell * 0.72f + gap, cell, h - cell * 0.72f - gap), 2.5f);
                break;
            }
            case StitchIconKind.Sales:
            {
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.1f, y + h * 0.14f, w * 0.8f, h * 0.72f), 3f);
                graphics.DrawLine(pen, x + w * 0.1f, y + h * 0.36f, x + w * 0.9f, y + h * 0.36f);
                graphics.DrawLine(pen, x + w * 0.25f, y + h * 0.58f, x + w * 0.55f, y + h * 0.58f);
                graphics.DrawLine(pen, x + w * 0.68f, y + h * 0.52f, x + w * 0.68f, y + h * 0.68f);
                break;
            }
            case StitchIconKind.Inventory:
            case StitchIconKind.Batch:
            {
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.1f, y + h * 0.18f, w * 0.8f, h * 0.68f), 2.5f);
                graphics.DrawLine(pen, x + w * 0.1f, y + h * 0.4f, x + w * 0.9f, y + h * 0.4f);
                graphics.DrawLine(pen, x + w * 0.36f, y + h * 0.58f, x + w * 0.64f, y + h * 0.58f);
                break;
            }
            case StitchIconKind.Catalog:
            {
                for (int i = 0; i < 3; i++)
                {
                    float rowY = y + h * (0.24f + i * 0.26f);
                    graphics.FillEllipse(brush, x + w * 0.12f, rowY - 1.5f, 3.2f, 3.2f);
                    graphics.DrawLine(pen, x + w * 0.34f, rowY, x + w * 0.88f, rowY);
                }
                break;
            }
            case StitchIconKind.Report:
            {
                graphics.DrawLine(pen, x + w * 0.12f, y + h * 0.84f, x + w * 0.88f, y + h * 0.84f);
                graphics.DrawLine(pen, x + w * 0.24f, y + h * 0.84f, x + w * 0.24f, y + h * 0.52f);
                graphics.DrawLine(pen, x + w * 0.5f, y + h * 0.84f, x + w * 0.5f, y + h * 0.24f);
                graphics.DrawLine(pen, x + w * 0.76f, y + h * 0.84f, x + w * 0.76f, y + h * 0.38f);
                break;
            }
            case StitchIconKind.Settings:
            {
                float r = w * 0.22f;
                graphics.DrawEllipse(pen, x + w * 0.5f - r, y + h * 0.5f - r, r * 2f, r * 2f);
                for (int i = 0; i < 8; i++)
                {
                    double angle = i * Math.PI / 4.0;
                    float x1 = x + w * 0.5f + (float)Math.Cos(angle) * (r * 1.15f);
                    float y1 = y + h * 0.5f + (float)Math.Sin(angle) * (r * 1.15f);
                    float x2 = x + w * 0.5f + (float)Math.Cos(angle) * (w * 0.42f);
                    float y2 = y + h * 0.5f + (float)Math.Sin(angle) * (h * 0.42f);
                    graphics.DrawLine(pen, x1, y1, x2, y2);
                }
                break;
            }
            case StitchIconKind.Store:
            {
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.16f, y + h * 0.42f, w * 0.68f, h * 0.44f), 2f);
                graphics.DrawPolygon(pen, [
                    new PointF(x + w * 0.1f, y + h * 0.42f),
                    new PointF(x + w * 0.2f, y + h * 0.16f),
                    new PointF(x + w * 0.8f, y + h * 0.16f),
                    new PointF(x + w * 0.9f, y + h * 0.42f)
                ]);
                break;
            }
            case StitchIconKind.Search:
            {
                float cr = w * 0.56f;
                graphics.DrawEllipse(pen, x + w * 0.12f, y + h * 0.12f, cr, cr);
                graphics.DrawLine(pen, x + w * 0.6f, y + h * 0.6f, x + w * 0.88f, y + h * 0.88f);
                break;
            }
            case StitchIconKind.Bell:
            {
                graphics.DrawArc(pen, x + w * 0.2f, y + h * 0.14f, w * 0.6f, h * 0.72f, 180, 180);
                graphics.DrawLine(pen, x + w * 0.2f, y + h * 0.5f, x + w * 0.14f, y + h * 0.72f);
                graphics.DrawLine(pen, x + w * 0.8f, y + h * 0.5f, x + w * 0.86f, y + h * 0.72f);
                graphics.DrawLine(pen, x + w * 0.14f, y + h * 0.72f, x + w * 0.86f, y + h * 0.72f);
                graphics.DrawArc(pen, x + w * 0.38f, y + h * 0.72f, w * 0.24f, h * 0.16f, 0, 180);
                break;
            }
            case StitchIconKind.Shield:
            {
                graphics.DrawPolygon(pen, [
                    new PointF(x + w * 0.5f, y + h * 0.1f),
                    new PointF(x + w * 0.84f, y + h * 0.24f),
                    new PointF(x + w * 0.78f, y + h * 0.64f),
                    new PointF(x + w * 0.5f, y + h * 0.9f),
                    new PointF(x + w * 0.22f, y + h * 0.64f),
                    new PointF(x + w * 0.16f, y + h * 0.24f)
                ]);
                graphics.DrawLine(pen, x + w * 0.36f, y + h * 0.5f, x + w * 0.47f, y + h * 0.61f);
                graphics.DrawLine(pen, x + w * 0.47f, y + h * 0.61f, x + w * 0.68f, y + h * 0.38f);
                break;
            }
            case StitchIconKind.Wallet:
            case StitchIconKind.Debt:
            {
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.12f, y + h * 0.22f, w * 0.76f, h * 0.56f), 2.5f);
                graphics.DrawLine(pen, x + w * 0.12f, y + h * 0.4f, x + w * 0.88f, y + h * 0.4f);
                graphics.FillEllipse(brush, x + w * 0.64f, y + h * 0.53f, 3.5f, 3.5f);
                break;
            }
            case StitchIconKind.Medicine:
            {
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f), 4f);
                graphics.DrawLine(pen, x + w * 0.5f, y + h * 0.32f, x + w * 0.5f, y + h * 0.68f);
                graphics.DrawLine(pen, x + w * 0.32f, y + h * 0.5f, x + w * 0.68f, y + h * 0.5f);
                break;
            }
            case StitchIconKind.Alert:
            {
                graphics.DrawPolygon(pen, [
                    new PointF(x + w * 0.5f, y + h * 0.12f),
                    new PointF(x + w * 0.88f, y + h * 0.84f),
                    new PointF(x + w * 0.12f, y + h * 0.84f)
                ]);
                graphics.DrawLine(pen, x + w * 0.5f, y + h * 0.38f, x + w * 0.5f, y + h * 0.6f);
                graphics.FillEllipse(brush, x + w * 0.5f - 1.5f, y + h * 0.7f, 3f, 3f);
                break;
            }
            case StitchIconKind.Import:
            {
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.14f, y + h * 0.56f, w * 0.72f, h * 0.28f), 2f);
                graphics.DrawLine(pen, x + w * 0.5f, y + h * 0.14f, x + w * 0.5f, y + h * 0.64f);
                graphics.DrawLine(pen, x + w * 0.33f, y + h * 0.46f, x + w * 0.5f, y + h * 0.64f);
                graphics.DrawLine(pen, x + w * 0.67f, y + h * 0.46f, x + w * 0.5f, y + h * 0.64f);
                break;
            }
            case StitchIconKind.Dispose:
            {
                graphics.DrawLine(pen, x + w * 0.2f, y + h * 0.26f, x + w * 0.8f, y + h * 0.26f);
                graphics.DrawLine(pen, x + w * 0.38f, y + h * 0.14f, x + w * 0.62f, y + h * 0.14f);
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.26f, y + h * 0.26f, w * 0.48f, h * 0.58f), 2f);
                graphics.DrawLine(pen, x + w * 0.42f, y + h * 0.42f, x + w * 0.42f, y + h * 0.7f);
                graphics.DrawLine(pen, x + w * 0.58f, y + h * 0.42f, x + w * 0.58f, y + h * 0.7f);
                break;
            }
            case StitchIconKind.Prescription:
            {
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.2f, y + h * 0.14f, w * 0.6f, h * 0.74f), 2.5f);
                graphics.DrawLine(pen, x + w * 0.35f, y + h * 0.36f, x + w * 0.65f, y + h * 0.36f);
                graphics.DrawLine(pen, x + w * 0.35f, y + h * 0.54f, x + w * 0.65f, y + h * 0.54f);
                graphics.DrawLine(pen, x + w * 0.35f, y + h * 0.7f, x + w * 0.54f, y + h * 0.7f);
                break;
            }
            case StitchIconKind.Return:
            {
                graphics.DrawArc(pen, x + w * 0.18f, y + h * 0.22f, w * 0.64f, h * 0.6f, -90, 220);
                graphics.DrawLine(pen, x + w * 0.48f, y + h * 0.22f, x + w * 0.24f, y + h * 0.22f);
                graphics.DrawLine(pen, x + w * 0.24f, y + h * 0.22f, x + w * 0.38f, y + h * 0.1f);
                graphics.DrawLine(pen, x + w * 0.24f, y + h * 0.22f, x + w * 0.38f, y + h * 0.35f);
                break;
            }
            case StitchIconKind.Promotion:
            {
                graphics.DrawLine(pen, x + w * 0.24f, y + h * 0.76f, x + w * 0.76f, y + h * 0.24f);
                graphics.DrawEllipse(pen, x + w * 0.18f, y + h * 0.18f, w * 0.24f, h * 0.24f);
                graphics.DrawEllipse(pen, x + w * 0.58f, y + h * 0.58f, w * 0.24f, h * 0.24f);
                break;
            }
            case StitchIconKind.Customer:
            case StitchIconKind.User:
            {
                graphics.DrawEllipse(pen, x + w * 0.34f, y + h * 0.14f, w * 0.32f, h * 0.32f);
                graphics.DrawArc(pen, x + w * 0.18f, y + h * 0.54f, w * 0.64f, h * 0.46f, 180, 180);
                break;
            }
            case StitchIconKind.Supplier:
            {
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.1f, y + h * 0.28f, w * 0.52f, h * 0.42f), 2f);
                graphics.DrawPolygon(pen, [
                    new PointF(x + w * 0.62f, y + h * 0.38f),
                    new PointF(x + w * 0.82f, y + h * 0.38f),
                    new PointF(x + w * 0.9f, y + h * 0.54f),
                    new PointF(x + w * 0.9f, y + h * 0.7f),
                    new PointF(x + w * 0.62f, y + h * 0.7f)
                ]);
                graphics.DrawEllipse(pen, x + w * 0.22f, y + h * 0.68f, w * 0.16f, h * 0.16f);
                graphics.DrawEllipse(pen, x + w * 0.68f, y + h * 0.68f, w * 0.16f, h * 0.16f);
                break;
            }
            case StitchIconKind.Logout:
            {
                graphics.DrawLine(pen, x + w * 0.44f, y + h * 0.18f, x + w * 0.18f, y + h * 0.18f);
                graphics.DrawLine(pen, x + w * 0.18f, y + h * 0.18f, x + w * 0.18f, y + h * 0.82f);
                graphics.DrawLine(pen, x + w * 0.18f, y + h * 0.82f, x + w * 0.44f, y + h * 0.82f);
                graphics.DrawLine(pen, x + w * 0.42f, y + h * 0.5f, x + w * 0.86f, y + h * 0.5f);
                graphics.DrawLine(pen, x + w * 0.7f, y + h * 0.32f, x + w * 0.86f, y + h * 0.5f);
                graphics.DrawLine(pen, x + w * 0.7f, y + h * 0.68f, x + w * 0.86f, y + h * 0.5f);
                break;
            }
            case StitchIconKind.Plus:
            {
                graphics.DrawLine(pen, x + w * 0.5f, y + h * 0.2f, x + w * 0.5f, y + h * 0.8f);
                graphics.DrawLine(pen, x + w * 0.2f, y + h * 0.5f, x + w * 0.8f, y + h * 0.5f);
                break;
            }
            case StitchIconKind.Export:
            {
                DrawRoundedStroke(graphics, pen, new RectangleF(x + w * 0.14f, y + h * 0.56f, w * 0.72f, h * 0.28f), 2f);
                graphics.DrawLine(pen, x + w * 0.5f, y + h * 0.64f, x + w * 0.5f, y + h * 0.14f);
                graphics.DrawLine(pen, x + w * 0.34f, y + h * 0.3f, x + w * 0.5f, y + h * 0.14f);
                graphics.DrawLine(pen, x + w * 0.66f, y + h * 0.3f, x + w * 0.5f, y + h * 0.14f);
                break;
            }
            case StitchIconKind.Refresh:
            {
                graphics.DrawArc(pen, x + w * 0.18f, y + h * 0.18f, w * 0.64f, h * 0.64f, 30, 285);
                graphics.DrawLine(pen, x + w * 0.68f, y + h * 0.16f, x + w * 0.82f, y + h * 0.28f);
                graphics.DrawLine(pen, x + w * 0.82f, y + h * 0.28f, x + w * 0.64f, y + h * 0.36f);
                break;
            }
        }
    }

    private static void DrawRoundedStroke(Graphics graphics, Pen pen, RectangleF bounds, float radius)
    {
        using GraphicsPath path = CreateRoundedRect(bounds, radius);
        graphics.DrawPath(pen, path);
    }
}

/// <summary>
/// Decorator attaching modern anti-aliased rounded Stitch styling to standard WinForms Buttons
/// without touching Button.Tag.
/// </summary>
public static class StitchButtonDecorator
{
    private sealed class ButtonSpec
    {
        public StitchButtonVariant Variant { get; set; }
        public StitchIconKind Icon { get; set; }
        public int BadgeCount { get; set; }
        public bool IsHovered { get; set; }
        public bool IsPressed { get; set; }
        public bool Hooked { get; set; }
    }

    private static readonly ConditionalWeakTable<Button, ButtonSpec> Specs = new();

    public static void Apply(Button button, StitchButtonVariant variant, StitchIconKind icon = StitchIconKind.None, int badgeCount = 0)
    {
        ArgumentNullException.ThrowIfNull(button);

        ButtonSpec spec = Specs.GetOrCreateValue(button);
        spec.Variant = variant;
        spec.Icon = icon;
        spec.BadgeCount = badgeCount;

        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.Transparent;
        button.FlatAppearance.MouseDownBackColor = Color.Transparent;
        button.UseVisualStyleBackColor = false;
        button.Cursor = Cursors.Hand;

        ApplyBaseProperties(button, variant);

        if (!spec.Hooked)
        {
            spec.Hooked = true;
            button.MouseEnter += (_, _) =>
            {
                spec.IsHovered = true;
                button.Invalidate();
            };
            button.MouseLeave += (_, _) =>
            {
                spec.IsHovered = false;
                spec.IsPressed = false;
                button.Invalidate();
            };
            button.MouseDown += (_, _) =>
            {
                spec.IsPressed = true;
                button.Invalidate();
            };
            button.MouseUp += (_, _) =>
            {
                spec.IsPressed = false;
                button.Invalidate();
            };
            button.Paint += OnButtonPaint;
        }

        button.Invalidate();
    }

    public static void UpdateBadgeCount(Button button, int badgeCount)
    {
        if (Specs.TryGetValue(button, out ButtonSpec? spec))
        {
            spec.BadgeCount = badgeCount;
            button.Invalidate();
        }
    }

    private static void ApplyBaseProperties(Button button, StitchButtonVariant variant)
    {
        switch (variant)
        {
            case StitchButtonVariant.Primary:
                button.BackColor = UITheme.Primary;
                button.ForeColor = Color.White;
                button.Font = UITheme.BoldFont;
                if (button.Height < 34) button.Height = 34;
                break;

            case StitchButtonVariant.Secondary:
                button.BackColor = UITheme.Surface;
                button.ForeColor = UITheme.TextSecondary;
                button.Font = UITheme.DefaultFont;
                if (button.Height < 34) button.Height = 34;
                break;

            case StitchButtonVariant.Danger:
                button.BackColor = UITheme.DangerSoft;
                button.ForeColor = UITheme.DangerText;
                button.Font = UITheme.BoldFont;
                if (button.Height < 34) button.Height = 34;
                break;

            case StitchButtonVariant.Mint:
                button.BackColor = UITheme.MintContainer;
                button.ForeColor = UITheme.MintText;
                button.Font = UITheme.BoldFont;
                if (button.Height < 34) button.Height = 34;
                break;

            case StitchButtonVariant.Nav:
                button.BackColor = UITheme.SidebarBackground;
                button.ForeColor = UITheme.TextSecondary;
                button.Font = UITheme.DefaultFont;
                break;

            case StitchButtonVariant.NavActive:
                button.BackColor = UITheme.SidebarActive;
                button.ForeColor = Color.White;
                button.Font = UITheme.BoldFont;
                break;

            case StitchButtonVariant.IconGhost:
                button.BackColor = UITheme.Surface;
                button.ForeColor = UITheme.TextSecondary;
                button.Font = UITheme.DefaultFont;
                break;
        }
    }

    private static void OnButtonPaint(object? sender, PaintEventArgs e)
    {
        if (sender is not Button button || !Specs.TryGetValue(button, out ButtonSpec? spec))
        {
            return;
        }

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color parentBg = button.Parent?.BackColor ?? UITheme.Background;
        using (var parentBrush = new SolidBrush(parentBg))
        {
            g.FillRectangle(parentBrush, button.ClientRectangle);
        }

        (Color fillColor, Color textColor, Color? borderColor) = ResolveColors(button, spec);
        RectangleF rect = new(0.5f, 0.5f, Math.Max(4f, button.Width - 2f), Math.Max(4f, button.Height - 2f));
        float radius = spec.Variant is StitchButtonVariant.Nav or StitchButtonVariant.NavActive ? 8f : 7f;

        using GraphicsPath path = StitchGraphics.CreateRoundedRect(rect, radius);
        using (var fillBrush = new SolidBrush(fillColor))
        {
            g.FillPath(fillBrush, path);
        }

        if (borderColor.HasValue)
        {
            using var pen = new Pen(borderColor.Value, 1f);
            g.DrawPath(pen, path);
        }

        if (button.Focused)
        {
            var focusRect = RectangleF.Inflate(rect, -1.5f, -1.5f);
            using GraphicsPath focusPath = StitchGraphics.CreateRoundedRect(focusRect, Math.Max(2f, radius - 1f));
            using var focusPen = new Pen(Color.FromArgb(95, UITheme.PrimaryHover), 1.5f);
            g.DrawPath(focusPen, focusPath);
        }

        bool isNav = spec.Variant is StitchButtonVariant.Nav or StitchButtonVariant.NavActive;
        bool hasIcon = spec.Icon != StitchIconKind.None;

        if (spec.Variant == StitchButtonVariant.IconGhost)
        {
            int iconSize = 18;
            var iconRect = new Rectangle((button.Width - iconSize) / 2, (button.Height - iconSize) / 2, iconSize, iconSize);
            StitchGraphics.DrawVectorIcon(g, iconRect, spec.Icon, textColor);

            if (spec.BadgeCount > 0)
            {
                string countText = spec.BadgeCount > 99 ? "99+" : spec.BadgeCount.ToString();
                var badgeBounds = new RectangleF(button.Width - 19f, 3f, 16f, 14f);
                using GraphicsPath badgePath = StitchGraphics.CreateRoundedRect(badgeBounds, 7f);
                using var badgeBrush = new SolidBrush(UITheme.Danger);
                g.FillPath(badgeBrush, badgePath);
                TextRenderer.DrawText(
                    g,
                    countText,
                    UITheme.MicroBoldFont,
                    Rectangle.Round(badgeBounds),
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            return;
        }

        string label = button.Text.Trim();
        if (isNav)
        {
            int textX = 12;
            if (hasIcon)
            {
                var iconRect = new Rectangle(12, (button.Height - 16) / 2, 16, 16);
                Color iconColor = spec.Variant == StitchButtonVariant.NavActive ? Color.White : UITheme.TextMuted;
                StitchGraphics.DrawVectorIcon(g, iconRect, spec.Icon, iconColor);
                textX = 36;
            }

            var textRect = new Rectangle(textX, 0, Math.Max(10, button.Width - textX - 8), button.Height);
            TextRenderer.DrawText(
                g,
                label,
                button.Font,
                textRect,
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            return;
        }

        if (hasIcon)
        {
            Size textSize = TextRenderer.MeasureText(label, button.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int iconSize = 15;
            int gap = string.IsNullOrEmpty(label) ? 0 : 6;
            int totalWidth = iconSize + gap + textSize.Width;
            int startX = Math.Max(8, (button.Width - totalWidth) / 2);

            var iconRect = new Rectangle(startX, (button.Height - iconSize) / 2, iconSize, iconSize);
            StitchGraphics.DrawVectorIcon(g, iconRect, spec.Icon, textColor);

            var textRect = new Rectangle(startX + iconSize + gap, 0, Math.Max(10, button.Width - (startX + iconSize + gap) - 6), button.Height);
            TextRenderer.DrawText(
                g,
                label,
                button.Font,
                textRect,
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            return;
        }

        var fullTextRect = new Rectangle(6, 0, Math.Max(10, button.Width - 12), button.Height);
        TextRenderer.DrawText(
            g,
            label,
            button.Font,
            fullTextRect,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    private static (Color Fill, Color Text, Color? Border) ResolveColors(Button button, ButtonSpec spec)
    {
        if (!button.Enabled)
        {
            return (UITheme.SurfaceLow, UITheme.TextMuted, UITheme.Border);
        }

        return spec.Variant switch
        {
            StitchButtonVariant.Primary => (
                spec.IsPressed ? UITheme.PrimaryDark : spec.IsHovered ? UITheme.PrimaryHover : UITheme.Primary,
                Color.White,
                null),
            StitchButtonVariant.Secondary => (
                spec.IsPressed ? UITheme.SurfaceMid : spec.IsHovered ? UITheme.SurfaceLow : UITheme.Surface,
                spec.IsHovered ? UITheme.Primary : UITheme.TextSecondary,
                spec.IsHovered ? UITheme.Primary : UITheme.InputBorder),
            StitchButtonVariant.Danger => (
                spec.IsPressed ? ColorTranslator.FromHtml("#FECDD3") : spec.IsHovered ? ColorTranslator.FromHtml("#FFE4E6") : UITheme.DangerSoft,
                UITheme.DangerText,
                UITheme.DangerBorder),
            StitchButtonVariant.Mint => (
                spec.IsPressed ? ColorTranslator.FromHtml("#4FDBC8") : spec.IsHovered ? ColorTranslator.FromHtml("#4FDBC8") : UITheme.MintContainer,
                UITheme.MintText,
                null),
            StitchButtonVariant.NavActive => (
                spec.IsHovered ? UITheme.Primary : UITheme.SidebarActive,
                Color.White,
                null),
            StitchButtonVariant.Nav => (
                spec.IsHovered ? UITheme.SurfaceLow : UITheme.SidebarBackground,
                spec.IsHovered ? UITheme.TextPrimary : UITheme.TextSecondary,
                null),
            StitchButtonVariant.IconGhost => (
                spec.IsHovered ? UITheme.SurfaceLow : UITheme.Surface,
                spec.IsHovered ? UITheme.Primary : UITheme.TextSecondary,
                spec.IsHovered ? UITheme.Border : null),
            _ => (UITheme.Surface, UITheme.TextPrimary, UITheme.Border)
        };
    }
}

/// <summary>
/// Decorator turning flat WinForms Panels into rounded Clinical Clarity surface cards.
/// </summary>
public static class StitchCardDecorator
{
    private sealed class CardSpec
    {
        public StitchCardVariant Variant { get; set; }
        public float Radius { get; set; }
        public bool Hooked { get; set; }
    }

    private static readonly ConditionalWeakTable<Panel, CardSpec> Specs = new();
    private static readonly PropertyInfo? DoubleBufferedProp = typeof(Control).GetProperty(
        "DoubleBuffered",
        BindingFlags.Instance | BindingFlags.NonPublic);

    public static void Apply(Panel panel, StitchCardVariant variant = StitchCardVariant.ElevatedWhite, float radius = 10f)
    {
        ArgumentNullException.ThrowIfNull(panel);

        CardSpec spec = Specs.GetOrCreateValue(panel);
        spec.Variant = variant;
        spec.Radius = radius;

        panel.BorderStyle = BorderStyle.None;
        panel.BackColor = variant switch
        {
            StitchCardVariant.SoftBlueTint => UITheme.SurfaceLow,
            StitchCardVariant.MintCallout => ColorTranslator.FromHtml("#F0FDF4"),
            _ => UITheme.Surface
        };
        DoubleBufferedProp?.SetValue(panel, true);

        if (!spec.Hooked)
        {
            spec.Hooked = true;
            panel.Resize += (_, _) => panel.Invalidate();
            panel.Paint += OnPanelPaint;
        }

        panel.Invalidate();
    }

    private static void OnPanelPaint(object? sender, PaintEventArgs e)
    {
        if (sender is not Panel panel || !Specs.TryGetValue(panel, out CardSpec? spec))
        {
            return;
        }

        Color parentBg = panel.Parent?.BackColor ?? UITheme.Background;
        (Color fillColor, Color borderColor, bool shadow) = spec.Variant switch
        {
            StitchCardVariant.SoftBlueTint => (UITheme.SurfaceLow, UITheme.Border, false),
            StitchCardVariant.MintCallout => (ColorTranslator.FromHtml("#F0FDF4"), ColorTranslator.FromHtml("#BBF7D0"), false),
            _ => (UITheme.Surface, UITheme.Border, true)
        };

        StitchGraphics.DrawCardSurface(
            e.Graphics,
            panel.ClientRectangle,
            parentBg,
            fillColor,
            borderColor,
            spec.Radius,
            shadow);
    }
}

/// <summary>
/// Executive KPI card matching the Stitch screen.png 4-card overview grid.
/// </summary>
public sealed class StitchKpiCard : Panel
{
    private string _title = string.Empty;
    private string _value = "0";
    private string _unitSuffix = string.Empty;
    private string _badgeText = string.Empty;
    private string _subtitle = string.Empty;
    private Color _accentColor = UITheme.Primary;
    private Color _iconBgColor = UITheme.SurfaceLow;
    private Color _badgeBgColor = UITheme.SurfaceLow;
    private Color _badgeTextColor = UITheme.Primary;
    private float _progressRatio = 0.7f;
    private StitchIconKind _icon = StitchIconKind.Wallet;
    private bool _hovered;

    public StitchKpiCard()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Margin = new Padding(0);
        Cursor = Cursors.Hand;
        Height = 132;
        MouseEnter += (_, _) =>
        {
            _hovered = true;
            Invalidate();
        };
        MouseLeave += (_, _) =>
        {
            _hovered = false;
            Invalidate();
        };
    }

    public void Configure(
        string title,
        string value,
        string unitSuffix,
        string badgeText,
        string subtitle,
        StitchIconKind icon,
        Color accentColor,
        Color iconBgColor,
        Color badgeBgColor,
        Color badgeTextColor,
        float progressRatio = 0.72f)
    {
        _title = title;
        _value = value;
        _unitSuffix = unitSuffix;
        _badgeText = badgeText;
        _subtitle = subtitle;
        _icon = icon;
        _accentColor = accentColor;
        _iconBgColor = iconBgColor;
        _badgeBgColor = badgeBgColor;
        _badgeTextColor = badgeTextColor;
        _progressRatio = Math.Clamp(progressRatio, 0f, 1f);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color parentBg = Parent?.BackColor ?? UITheme.Background;
        Color border = _hovered ? UITheme.PrimaryHover : UITheme.Border;
        StitchGraphics.DrawCardSurface(g, ClientRectangle, parentBg, UITheme.Surface, border, 11f, drawShadow: true, glowColor: _accentColor);

        int padX = 14;
        int padTop = 11;

        var titleRect = new Rectangle(padX, padTop + 2, Math.Max(40, Width - padX * 2 - 38), 20);
        TextRenderer.DrawText(
            g,
            _title.ToUpperInvariant(),
            UITheme.MicroBoldFont,
            titleRect,
            UITheme.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        var iconTile = new Rectangle(Width - padX - 32, padTop, 32, 32);
        using (GraphicsPath tilePath = StitchGraphics.CreateRoundedRect(iconTile, 8f))
        using (var tileBrush = new SolidBrush(_iconBgColor))
        {
            g.FillPath(tileBrush, tilePath);
        }

        StitchGraphics.DrawVectorIcon(g, new Rectangle(iconTile.X + 7, iconTile.Y + 7, 18, 18), _icon, _accentColor);

        int valueY = padTop + 27;
        Font valueFont = Width < 210 ? UITheme.CurrencyCompactFont : UITheme.CurrencyPosFont;
        Size valueSize = TextRenderer.MeasureText(g, _value, valueFont, new Size(Width - padX * 2, 30), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        var valueRect = new Rectangle(padX, valueY, Math.Min(valueSize.Width + 4, Width - padX * 2), 28);
        Color valueColor = _accentColor == UITheme.Danger ? UITheme.Danger : UITheme.TextPrimary;
        TextRenderer.DrawText(
            g,
            _value,
            valueFont,
            valueRect,
            valueColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        if (!string.IsNullOrWhiteSpace(_unitSuffix))
        {
            int suffixX = valueRect.Right + 4;
            int suffixWidth = Width - suffixX - padX;
            if (suffixWidth >= 14)
            {
                var suffixRect = new Rectangle(suffixX, valueY + 5, suffixWidth, 20);
                TextRenderer.DrawText(
                    g,
                    _unitSuffix,
                    UITheme.SmallFont,
                    suffixRect,
                    UITheme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        int metaY = valueY + 32;
        int subStartX = padX;
        if (!string.IsNullOrWhiteSpace(_badgeText))
        {
            int maxBadgeWidth = string.IsNullOrWhiteSpace(_subtitle)
                ? Width - padX * 2
                : Math.Max(58, (int)((Width - padX * 2) * 0.56f));
            Size badgeTextSize = TextRenderer.MeasureText(g, _badgeText, UITheme.MicroBoldFont, new Size(maxBadgeWidth, 20), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int badgeWidth = Math.Min(badgeTextSize.Width + 14, maxBadgeWidth);
            var badgeRect = new RectangleF(padX, metaY, badgeWidth, 20f);
            StitchGraphics.DrawPillBadge(g, badgeRect, _badgeText, UITheme.MicroBoldFont, _badgeBgColor, _badgeTextColor);
            subStartX = padX + badgeWidth + 6;
        }

        if (!string.IsNullOrWhiteSpace(_subtitle) && Width - subStartX - padX >= 28)
        {
            var subRect = new Rectangle(subStartX, metaY, Width - subStartX - padX, 20);
            TextRenderer.DrawText(
                g,
                _subtitle,
                UITheme.SmallFont,
                subRect,
                UITheme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        int barY = Height - 12;
        int barWidth = Math.Max(24, Width - padX * 2);
        var trackRect = new RectangleF(padX, barY, barWidth, 4.5f);
        using GraphicsPath trackPath = StitchGraphics.CreateRoundedRect(trackRect, 2.25f);
        using (var trackBrush = new SolidBrush(UITheme.SurfaceMid))
        {
            g.FillPath(trackBrush, trackPath);
        }

        float fillWidth = Math.Max(6f, barWidth * _progressRatio);
        var fillRect = new RectangleF(padX, barY, fillWidth, 4.5f);
        using GraphicsPath fillPath = StitchGraphics.CreateRoundedRect(fillRect, 2.25f);
        using var fillBrush = new SolidBrush(_accentColor);
        g.FillPath(fillBrush, fillPath);
    }
}

/// <summary>
/// Rounded search box with magnifying glass vector icon and [F3] keycap badge.
/// </summary>
public sealed class StitchSearchBox : Panel
{
    private readonly TextBox _textBox;
    private readonly string _shortcutTag;
    private bool _focused;

    public event EventHandler? SearchSubmitted;

    public StitchSearchBox(string placeholder = "Tìm kiếm thuốc theo tên, hoạt chất, số lô (F3)...", string shortcutTag = "F3")
    {
        _shortcutTag = shortcutTag;
        DoubleBuffered = true;
        Height = 38;
        Width = 420;
        BackColor = UITheme.Surface;
        Padding = new Padding(36, 9, string.IsNullOrEmpty(shortcutTag) ? 12 : 50, 7);

        _textBox = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = UITheme.Surface,
            ForeColor = UITheme.TextPrimary,
            Font = UITheme.DefaultFont,
            PlaceholderText = placeholder
        };

        _textBox.GotFocus += (_, _) =>
        {
            _focused = true;
            Invalidate();
        };
        _textBox.LostFocus += (_, _) =>
        {
            _focused = false;
            Invalidate();
        };
        _textBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SearchSubmitted?.Invoke(this, EventArgs.Empty);
            }
        };

        Controls.Add(_textBox);
        Click += (_, _) => _textBox.Focus();
    }

    [AllowNull]
    public override string Text
    {
        get => _textBox.Text;
        set => _textBox.Text = value ?? string.Empty;
    }

    public void FocusInput()
    {
        _textBox.Focus();
        _textBox.SelectAll();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color parentBg = Parent?.BackColor ?? UITheme.Surface;
        Color border = _focused ? UITheme.Primary : UITheme.InputBorder;
        StitchGraphics.DrawCardSurface(g, ClientRectangle, parentBg, UITheme.Surface, border, 8f, drawShadow: false);

        StitchGraphics.DrawVectorIcon(g, new Rectangle(12, (Height - 15) / 2, 15, 15), StitchIconKind.Search, _focused ? UITheme.Primary : UITheme.TextMuted);

        if (!string.IsNullOrEmpty(_shortcutTag))
        {
            var badgeRect = new RectangleF(Width - 44f, (Height - 22f) / 2f, 34f, 22f);
            StitchGraphics.DrawPillBadge(g, badgeRect, _shortcutTag, UITheme.MicroBoldFont, UITheme.SurfaceLow, UITheme.TextSecondary, UITheme.Border);
        }
    }
}

/// <summary>
/// Owner-drawn segmented pill TabControl renderer matching the Stitch tab strip.
/// </summary>
public static class StitchTabRenderer
{
    private static readonly ConditionalWeakTable<TabControl, object> AttachedTabs = new();

    public static void Apply(TabControl tabControl)
    {
        ArgumentNullException.ThrowIfNull(tabControl);
        if (AttachedTabs.TryGetValue(tabControl, out _))
        {
            return;
        }

        AttachedTabs.Add(tabControl, new object());
        tabControl.DrawMode = TabDrawMode.OwnerDrawFixed;
        tabControl.SizeMode = TabSizeMode.Fixed;
        tabControl.Padding = new Point(14, 6);
        tabControl.ItemSize = new Size(224, 36);
        tabControl.Font = UITheme.BoldFont;

        tabControl.DrawItem += OnDrawTabItem;
    }

    private static void OnDrawTabItem(object? sender, DrawItemEventArgs e)
    {
        if (sender is not TabControl tabControl || e.Index < 0 || e.Index >= tabControl.TabPages.Count)
        {
            return;
        }

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        using (var bgBrush = new SolidBrush(UITheme.Background))
        {
            g.FillRectangle(bgBrush, e.Bounds);
        }

        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected || tabControl.SelectedIndex == e.Index;
        RectangleF pillBounds = new(e.Bounds.X + 2f, e.Bounds.Y + 2f, Math.Max(12f, e.Bounds.Width - 6f), Math.Max(12f, e.Bounds.Height - 5f));

        Color fillColor = selected ? UITheme.Primary : UITheme.SurfaceLow;
        Color textColor = selected ? Color.White : UITheme.TextSecondary;
        Color? borderColor = selected ? null : UITheme.Border;

        using GraphicsPath pillPath = StitchGraphics.CreateRoundedRect(pillBounds, 8f);
        using (var fillBrush = new SolidBrush(fillColor))
        {
            g.FillPath(fillBrush, pillPath);
        }

        if (borderColor.HasValue)
        {
            using var pen = new Pen(borderColor.Value, 1f);
            g.DrawPath(pen, pillPath);
        }

        string title = tabControl.TabPages[e.Index].Text;
        Font tabFont = selected ? UITheme.BoldFont : UITheme.DefaultFont;
        TextRenderer.DrawText(
            g,
            title,
            tabFont,
            Rectangle.Round(pillBounds),
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}

/// <summary>
/// DataGridView enhancements: double buffering, hover wash, and semantic rounded pill badges.
/// </summary>
public static class StitchDataGridDecorator
{
    private sealed class GridSpec
    {
        public int HoverRowIndex { get; set; } = -1;
        public HashSet<string> BadgeColumns { get; } = new(StringComparer.OrdinalIgnoreCase);
        public bool HoverHooked { get; set; }
        public bool BadgeHooked { get; set; }
    }

    private static readonly ConditionalWeakTable<DataGridView, GridSpec> Specs = new();
    private static readonly PropertyInfo? DoubleBufferedProp = typeof(Control).GetProperty(
        "DoubleBuffered",
        BindingFlags.Instance | BindingFlags.NonPublic);

    public static void EnhanceGrid(DataGridView grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        DoubleBufferedProp?.SetValue(grid, true);

        GridSpec spec = Specs.GetOrCreateValue(grid);
        if (spec.HoverHooked)
        {
            return;
        }

        spec.HoverHooked = true;
        grid.CellMouseEnter += (_, e) =>
        {
            if (e.RowIndex != spec.HoverRowIndex)
            {
                int prev = spec.HoverRowIndex;
                spec.HoverRowIndex = e.RowIndex;
                if (prev >= 0 && prev < grid.Rows.Count)
                {
                    grid.InvalidateRow(prev);
                }

                if (e.RowIndex >= 0 && e.RowIndex < grid.Rows.Count)
                {
                    grid.InvalidateRow(e.RowIndex);
                }
            }
        };

        grid.MouseLeave += (_, _) =>
        {
            int prev = spec.HoverRowIndex;
            spec.HoverRowIndex = -1;
            if (prev >= 0 && prev < grid.Rows.Count)
            {
                grid.InvalidateRow(prev);
            }
        };

        grid.RowPrePaint += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex == spec.HoverRowIndex && !grid.Rows[e.RowIndex].Selected)
            {
                if (grid.Rows[e.RowIndex].DefaultCellStyle.BackColor.IsEmpty)
                {
                    e.PaintParts &= ~DataGridViewPaintParts.Background;
                    using var hoverBrush = new SolidBrush(ColorTranslator.FromHtml("#F0FDFA"));
                    e.Graphics.FillRectangle(hoverBrush, e.RowBounds);
                }
            }
        };
    }

    public static void EnableStatusBadgeRendering(DataGridView grid, params string[] columnPropertyNamesOrHeaders)
    {
        ArgumentNullException.ThrowIfNull(grid);
        EnhanceGrid(grid);

        GridSpec spec = Specs.GetOrCreateValue(grid);
        foreach (string col in columnPropertyNamesOrHeaders)
        {
            if (!string.IsNullOrWhiteSpace(col))
            {
                spec.BadgeColumns.Add(col.Trim());
            }
        }

        if (spec.BadgeHooked)
        {
            return;
        }

        spec.BadgeHooked = true;
        grid.CellPainting += (sender, e) => OnCellPainting(sender, e, spec);
    }

    private static void OnCellPainting(object? sender, DataGridViewCellPaintingEventArgs e, GridSpec spec)
    {
        if (sender is not DataGridView grid || e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is null)
        {
            return;
        }

        DataGridViewColumn col = grid.Columns[e.ColumnIndex];
        if (!spec.BadgeColumns.Contains(col.DataPropertyName) && !spec.BadgeColumns.Contains(col.HeaderText))
        {
            return;
        }

        string text = e.FormattedValue?.ToString()?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) == DataGridViewElementStates.Selected);

        (Color backColor, Color textColor, Color borderColor, Color? dotColor) = ResolveBadgePalette(text);
        if (e.CellBounds.Width < 74)
        {
            dotColor = null;
        }

        int maxPillWidth = Math.Max(26, e.CellBounds.Width - 6);
        Size textSize = TextRenderer.MeasureText(text, UITheme.MicroBoldFont, new Size(maxPillWidth - 8, 20), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        int pillWidth = Math.Min(maxPillWidth, textSize.Width + (dotColor.HasValue ? 20 : 12));
        int pillHeight = Math.Min(22, Math.Max(18, e.CellBounds.Height - 10));

        int pillX = e.CellBounds.X + Math.Max(3, (e.CellBounds.Width - pillWidth) / 2);
        int pillY = e.CellBounds.Y + (e.CellBounds.Height - pillHeight) / 2;

        StitchGraphics.DrawPillBadge(
            e.Graphics,
            new RectangleF(pillX, pillY, pillWidth, pillHeight),
            text,
            UITheme.MicroBoldFont,
            backColor,
            textColor,
            borderColor,
            dotColor);

        e.Paint(e.CellBounds, DataGridViewPaintParts.Border);
        e.Handled = true;
    }

    private static (Color Back, Color Text, Color Border, Color? Dot) ResolveBadgePalette(string value)
    {
        string lower = value.ToLowerInvariant();

        if (lower.Contains("hết hạn") || lower.Contains("nguy cấp") || lower.Contains("critical")
            || lower.Contains("expired") || lower.Contains("đã hủy") || lower.Contains("cancelled")
            || lower.Contains("disposed") || lower.Contains("xuất hủy") || lower.Contains("urgent")
            || lower.Contains("khóa") || lower.Contains("inactive"))
        {
            return (UITheme.DangerSoft, UITheme.DangerText, UITheme.DangerBorder, UITheme.Danger);
        }

        if (lower.Contains("cận date") || lower.Contains("nháp") || lower.Contains("draft")
            || lower.Contains("chờ") || lower.Contains("pending") || lower.Contains("warning")
            || lower.Contains("cảnh báo") || lower.Contains("kiểm nhận") || lower.Contains("reordersoon")
            || lower.Contains("hết tồn") || lower.Contains("depleted") || lower.Contains("sắp"))
        {
            return (UITheme.WarningSoft, UITheme.WarningText, UITheme.WarningBorder, UITheme.Warning);
        }

        if (lower.Contains("an toàn") || lower.Contains("active") || lower.Contains("hoàn tất")
            || lower.Contains("đã duyệt") || lower.Contains("completed") || lower.Contains("fulfilled")
            || lower.Contains("đã cấp") || lower.Contains("hoạt động") || lower.Contains("stable")
            || lower.Contains("đã thanh toán") || lower.Contains("đã nhập") || lower.Contains("hiệu lực"))
        {
            return (UITheme.SuccessSoft, ColorTranslator.FromHtml("#047857"), UITheme.SuccessBorder, UITheme.Success);
        }

        if (lower.Contains("rx") || lower.Contains("vip") || lower.Contains("gold") || lower.Contains("admin"))
        {
            return (UITheme.SurfaceLow, UITheme.PrimaryDark, UITheme.Border, UITheme.Primary);
        }

        if (lower.Contains("silver") || lower.Contains("warehouse"))
        {
            return (ColorTranslator.FromHtml("#E0F2FE"), ColorTranslator.FromHtml("#075985"), ColorTranslator.FromHtml("#BAE6FD"), null);
        }

        return (UITheme.SurfaceLow, UITheme.TextSecondary, UITheme.Border, null);
    }
}
