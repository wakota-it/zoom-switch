using System.Runtime.InteropServices;
using Accessibility;

namespace Ekran;

// Some Zoom menu items expose their checked state through MSAA instead of TogglePattern.
internal static class LegacyAccessibility
{
    [DllImport("oleacc.dll")]
    static extern int AccessibleObjectFromWindow(nint hwnd, uint objectId, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object accessible);
    [DllImport("oleacc.dll")]
    static extern int AccessibleChildren(IAccessible container, int start, int count, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 2)] object[] children, out int obtained);
    [DllImport("oleacc.dll")]
    static extern int AccessibleObjectFromPoint(Point point, [MarshalAs(UnmanagedType.Interface)] out IAccessible accessible, [MarshalAs(UnmanagedType.Struct)] out object child);
    internal sealed record Item(IAccessible Accessible, object Child)
    {
        public bool Checked
        {
            get
            {
                uint state = Convert.ToUInt32(Accessible.get_accState(Child));
                if ((state & 32) != 0) throw new NotSupportedException(L.T("Nie można potwierdzić ustawienia mikrofonów uczestników."));
                return (state & 16) != 0;
            }
        }
        public void Invoke() => Accessible.accDoDefaultAction(Child);

    }
    internal static Item? At(nint window, string name, Rectangle bounds)
    {
        if (bounds.Width < 2 || bounds.Height < 2) return null;
        var point = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        // Read the accessible object at the observed control, without moving the mouse.
        // Reject another window covering that point; never act on an unrelated control.
        if (Native.GetAncestor(Native.WindowFromPoint(point), 2) != Native.GetAncestor(window, 2)) return null;
        try
        {
            if (AccessibleObjectFromPoint(point, out var accessible, out var child) != 0) return null;
            string actual = accessible.get_accName(child)?.Split(',')[0].Trim() ?? "";
            if (!actual.Equals(name.Split(',')[0].Trim(), StringComparison.OrdinalIgnoreCase)) return null;
            return new(accessible, child);
        }
        catch (COMException) { return null; }
        catch (NotImplementedException) { return null; }
    }
    internal static Item? Find(nint window, string name)
    {
        var iid = new Guid("618736e0-3c3d-11cf-810c-00aa00389b71");
        if (AccessibleObjectFromWindow(window, 0xFFFFFFFC, ref iid, out object root) != 0 || root is not IAccessible acc) return null;
        int remaining = 1200;
        return Search(acc, name.Split(',')[0].Trim(), 0, ref remaining);
    }
    static Item? Search(IAccessible root, string name, int depth, ref int remaining)
    {
        if (depth > 48 || remaining-- <= 0) return null;
        try
        {
            if (Convert.ToInt32(root.get_accRole(0)) is not (9 or 10) && string.Equals(root.get_accName(0)?.Split(',')[0].Trim(), name, StringComparison.OrdinalIgnoreCase)) return new(root, 0);
            int count = Math.Min(root.accChildCount, Math.Min(remaining, 400));
            if (count <= 0) return null;
            var children = new object[count];
            if (AccessibleChildren(root, 0, count, children, out int obtained) < 0) return null;
            for (int i = 0; i < obtained && remaining > 0; i++)
            {
                if (children[i] is IAccessible child)
                {
                    var result = Search(child, name, depth + 1, ref remaining); if (result != null) return result;
                }
                else if (children[i] is int id)
                {
                    remaining--;
                    object? nested = null;
                    try { nested = root.get_accChild(id); } catch (COMException) { }
                    if (nested is IAccessible childObject)
                    {
                        var result = Search(childObject, name, depth + 1, ref remaining); if (result != null) return result;
                    }
                    if (Convert.ToInt32(root.get_accRole(id)) is not (9 or 10) && string.Equals(root.get_accName(id)?.Split(',')[0].Trim(), name, StringComparison.OrdinalIgnoreCase)) return new(root, id);
                }
            }
        }
        catch (COMException) { }
        catch (NotImplementedException) { }
        return null;
    }
}
