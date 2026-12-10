using System.Drawing;
using System.Windows.Forms;

namespace Snatch;

/// <summary>트레이 우클릭 메뉴를 앱 톤(어두운 배경 · 초록 포인트)으로 그리는 렌더러.</summary>
internal sealed class TrayMenuRenderer : ToolStripProfessionalRenderer
{
    public TrayMenuRenderer() : base(new DarkColors()) { RoundedEdges = false; }

    private sealed class DarkColors : ProfessionalColorTable
    {
        private static readonly Color Bg = Color.FromArgb(0x1E, 0x1E, 0x24);
        private static readonly Color Hover = Color.FromArgb(0x2D, 0x2D, 0x36);
        private static readonly Color Accent = Color.FromArgb(0x33, 0xFF, 0x33);
        private static readonly Color Line = Color.FromArgb(0x3A, 0x3A, 0x44);

        public DarkColors() { UseSystemColors = false; }

        public override Color ToolStripDropDownBackground => Bg;
        public override Color ImageMarginGradientBegin => Bg;
        public override Color ImageMarginGradientMiddle => Bg;
        public override Color ImageMarginGradientEnd => Bg;
        public override Color MenuBorder => Line;
        public override Color MenuItemBorder => Accent;
        public override Color MenuItemSelected => Hover;
        public override Color MenuItemSelectedGradientBegin => Hover;
        public override Color MenuItemSelectedGradientEnd => Hover;
        public override Color MenuItemPressedGradientBegin => Hover;
        public override Color MenuItemPressedGradientEnd => Hover;
        public override Color SeparatorDark => Line;
        public override Color SeparatorLight => Bg;
        public override Color CheckBackground => Hover;
        public override Color CheckSelectedBackground => Hover;
        public override Color CheckPressedBackground => Hover;
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Selected ? Color.White : Color.FromArgb(0xE6, 0xE8, 0xEC);
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Color.FromArgb(0x33, 0xFF, 0x33);
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        using var brush = new SolidBrush(Color.FromArgb(0x33, 0xFF, 0x33));
        e.Graphics.FillRectangle(brush, e.ImageRectangle.X + 3, e.ImageRectangle.Y + 3, 6, 6);   // 체크 표시 = 초록 점
    }
}
