namespace PcStatDisplay.Layout;

/// <summary>Which edges of a card a resize grip moves (a corner moves two).</summary>
[Flags]
public enum ResizeEdge { None = 0, Left = 1, Top = 2, Right = 4, Bottom = 8 }
