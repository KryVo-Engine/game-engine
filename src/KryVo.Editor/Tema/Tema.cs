using System.Numerics;
using ImGuiNET;

namespace KryVo.Editor;

static class Tema
{
    public static readonly Vector4 Brasa = new(1f, 0.478f, 0.184f, 1);
    public static readonly Vector4 BrasaClara = new(1f, 0.69f, 0.4f, 1);
    public static readonly Vector4 Suave = new(0.55f, 0.58f, 0.65f, 1);

    static Vector4 C(int rgb, float a = 1) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, a);

    public static void Aplicar()
    {
        var s = ImGui.GetStyle();
        s.WindowPadding = new(10, 8); s.FramePadding = new(8, 4); s.ItemSpacing = new(8, 6); s.ItemInnerSpacing = new(6, 4);
        s.WindowRounding = 0; s.ChildRounding = 4; s.FrameRounding = 4; s.PopupRounding = 6; s.GrabRounding = 4; s.TabRounding = 4;
        s.ScrollbarRounding = 6; s.ScrollbarSize = 12; s.WindowBorderSize = 1; s.FrameBorderSize = 0; s.IndentSpacing = 14;

        var c = s.Colors;
        c[(int)ImGuiCol.WindowBg] = C(0x1b1e25); c[(int)ImGuiCol.ChildBg] = C(0x1b1e25); c[(int)ImGuiCol.PopupBg] = C(0x232731);
        c[(int)ImGuiCol.Border] = C(0x2d323d); c[(int)ImGuiCol.Text] = C(0xd7dae2); c[(int)ImGuiCol.TextDisabled] = C(0x8b92a3);
        c[(int)ImGuiCol.FrameBg] = C(0x101319); c[(int)ImGuiCol.FrameBgHovered] = C(0x1a1f29); c[(int)ImGuiCol.FrameBgActive] = C(0x242b38);
        c[(int)ImGuiCol.TitleBg] = C(0x14161b); c[(int)ImGuiCol.TitleBgActive] = C(0x14161b);
        c[(int)ImGuiCol.MenuBarBg] = C(0x14161b);
        c[(int)ImGuiCol.Button] = C(0x2a2f3b); c[(int)ImGuiCol.ButtonHovered] = C(0x3a4150); c[(int)ImGuiCol.ButtonActive] = C(0xff7a2f);
        c[(int)ImGuiCol.Header] = C(0x2a2f3b); c[(int)ImGuiCol.HeaderHovered] = C(0x3a2a1f); c[(int)ImGuiCol.HeaderActive] = C(0x553a27);
        c[(int)ImGuiCol.CheckMark] = Brasa; c[(int)ImGuiCol.SliderGrab] = Brasa; c[(int)ImGuiCol.SliderGrabActive] = BrasaClara;
        c[(int)ImGuiCol.Separator] = C(0x2d323d); c[(int)ImGuiCol.SeparatorHovered] = Brasa; c[(int)ImGuiCol.SeparatorActive] = Brasa;
        c[(int)ImGuiCol.ScrollbarBg] = C(0x14161b); c[(int)ImGuiCol.ScrollbarGrab] = C(0x3a4150);
        c[(int)ImGuiCol.TextSelectedBg] = C(0xff7a2f, 0.35f); c[(int)ImGuiCol.DragDropTarget] = Brasa;
    }
}
