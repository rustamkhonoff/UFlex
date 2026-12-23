using System;
using System.Runtime.InteropServices;

namespace UFlex
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct FlexRect
    {
        public int node;
        public float x, y, width, height;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal unsafe delegate void MeasureCallback(
        int tree, int node, float width, int widthMode, float height, int heightMode, float* size);

    internal static unsafe class FlexNative
    {
#if !UNITY_EDITOR && ENABLE_IL2CPP
        private const string Lib = "__Internal";
#else
        private const string Lib = "uflex_native";
#endif
        private const CallingConvention Cdecl = CallingConvention.Cdecl;

        [DllImport(Lib, CallingConvention = Cdecl)] public static extern int flx_style_size();
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern IntPtr flx_tree_create(int id, MeasureCallback measure);
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern void flx_tree_destroy(IntPtr tree);
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern void flx_tree_config(IntPtr tree, float pointScaleFactor, int errata);
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern int flx_node_create(IntPtr tree);
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern void flx_node_destroy(IntPtr tree, int node);
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern void flx_node_set_children(IntPtr tree, int node, int* children, int count);
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern void flx_node_set_measured(IntPtr tree, int node, int measured, int isText);
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern void flx_set_styles(IntPtr tree, int* nodes, FlexStyle* styles, int count);
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern void flx_mark_dirty(IntPtr tree, int* nodes, int count);
        [DllImport(Lib, CallingConvention = Cdecl)] public static extern int flx_calculate(IntPtr tree, int root, float width, float height, int direction, FlexRect* result, int capacity);
    }
}
