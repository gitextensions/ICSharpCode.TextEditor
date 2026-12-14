// <file>
//     <copyright see="prj:///doc/copyright.txt"/>
//     <license see="prj:///doc/license.txt"/>
//     <owner name="Mike Krüger" email="mike@icsharpcode.net"/>
//     <version>$Revision$</version>
// </file>

using System;
using System.Collections.Generic;

namespace ICSharpCode.TextEditor.Document
{
    /// <summary>
    ///     Maps logical document lines to visual rows.
    ///     When <see cref="ITextEditorProperties.WordWrap"/> is disabled the mapping is
    ///     identical to the plain <see cref="LineManager"/> mapping (one row per visible
    ///     line); when enabled, each visible logical line occupies as many rows as its
    ///     measured width requires at the current wrap width.
    /// </summary>
    internal sealed class VisualRowMapping
    {
        private readonly IDocument document;
        private readonly LineManager lineManager;

        private Func<LineSegment, int[]> rowStartsProvider;
        private Func<int> wrapWidthProvider;

        private readonly Dictionary<int, int[]> rowStartsCache = new();
        private int[] prefixRows = [];
        private int prefixRowCount = -1;
        private int cachedWidth = -1;
        private object cachedFont;

        /// <summary>
        ///     Creates a new mapping for the given document.
        /// </summary>
        public VisualRowMapping(IDocument document, LineManager lineManager)
        {
            this.document = document;
            this.lineManager = lineManager;

            lineManager.LineLengthChanged += OnLineLengthChanged;
            lineManager.LineCountChanged += OnLineCountChanged;
            lineManager.LineDeleted += OnLineDeleted;
            document.FoldingManager.FoldingsChanged += OnFoldingsChanged;
        }

        /// <summary>
        ///     Registers the providers used to lazily compute the row start offsets of a
        ///     line (column offsets of the first character of each row, relative to the
        ///     start of the line) and the current wrap width.
        /// </summary>
        public void SetMeasurementContext(Func<LineSegment, int[]> rowStartsProvider, Func<int> wrapWidthProvider)
        {
            this.rowStartsProvider = rowStartsProvider;
            this.wrapWidthProvider = wrapWidthProvider;
            InvalidateAll();
        }

        /// <summary>
        ///     Gets whether word wrap is currently enabled.
        /// </summary>
        public bool WrapEnabled => document.TextEditorProperties.WordWrap;

        /// <summary>
        ///     Gets the first visual row of the given logical line.
        /// </summary>
        public int GetVisibleLine(int logicalLine)
        {
            if (!WrapEnabled)
                return lineManager.GetVisibleLine(logicalLine);

            var prefix = EnsurePrefix();
            var n = prefix.Length - 1;
            if (logicalLine < 0)
                return 0;
            if (logicalLine >= n)
                return prefix[n];

            return prefix[logicalLine];
        }

        /// <summary>
        ///     Gets the logical line that occupies the given visual row.
        /// </summary>
        public int GetFirstLogicalLine(int visualLine)
        {
            if (!WrapEnabled)
                return lineManager.GetFirstLogicalLine(visualLine);

            var prefix = EnsurePrefix();
            var n = prefix.Length - 1;

            if (visualLine < 0)
                return 0;
            if (visualLine >= prefix[n])
                visualLine = prefix[n] - 1;

            var lo = 0;
            var hi = n;
            while (lo < hi)
            {
                var mid = (lo + hi + 1) / 2;
                if (prefix[mid] <= visualLine)
                    lo = mid;
                else
                    hi = mid - 1;
            }

            return lo;
        }

        /// <summary>
        ///     Gets the last logical line that occupies the given visual row.
        /// </summary>
        public int GetLastLogicalLine(int visualLine)
        {
            if (!WrapEnabled)
                return lineManager.GetLastLogicalLine(visualLine);

            // with wrap on (folding off), a row belongs to exactly one logical line
            return GetFirstLogicalLine(visualLine);
        }

        /// <summary>
        ///     Gets the row-within-line offset of the given visual row.
        ///     Always 0 when word wrap is disabled.
        /// </summary>
        public int GetRowWithinLine(int visualLine)
        {
            if (!WrapEnabled)
                return 0;

            var total = GetTotalRowCount();
            if (visualLine < 0)
                visualLine = 0;
            if (visualLine >= total)
                visualLine = total - 1;

            var line = GetFirstLogicalLine(visualLine);
            return visualLine - GetVisibleLine(line);
        }

        /// <summary>
        ///     Gets the total number of visual rows in the document.
        /// </summary>
        public int GetTotalRowCount()
        {
            if (!WrapEnabled)
                return lineManager.GetVisibleLine(lineManager.TotalNumberOfLines - 1) + 1;

            var prefix = EnsurePrefix();
            return prefix[prefix.Length - 1];
        }

        /// <summary>
        ///     Gets the number of visual rows the given logical line occupies.
        /// </summary>
        public int GetRowCount(int line)
        {
            if (!WrapEnabled)
                return 1;

            return GetRowStarts(line).Length;
        }

        /// <summary>
        ///     Gets the visual row containing the given position (logical line and column).
        /// </summary>
        public int GetRowForPosition(int line, int column)
        {
            if (!WrapEnabled)
                return lineManager.GetVisibleLine(line);

            var starts = GetRowStarts(line);
            var row = 0;
            for (var i = starts.Length - 1; i >= 0; i--)
            {
                if (column >= starts[i])
                {
                    row = i;
                    break;
                }
            }

            return GetVisibleLine(line) + row;
        }

        /// <summary>
        ///     Gets the row start offsets of the given logical line: the column of the
        ///     first character of each row, relative to the start of the line. The first
        ///     entry is always 0; the last row extends to the end of the line.
        /// </summary>
        public int[] GetRowStarts(int line)
        {
            if (!WrapEnabled)
                return [0];

            CheckContext();

            if (rowStartsCache.TryGetValue(line, out var starts))
                return starts;

            starts = rowStartsProvider?.Invoke(lineManager.GetLineSegment(line)) ?? [0];
            rowStartsCache[line] = starts;
            return starts;
        }

        /// <summary>
        ///     Invalidates the cached row start offsets and the row prefix sums.
        /// </summary>
        public void InvalidateAll()
        {
            rowStartsCache.Clear();
            prefixRowCount = -1;
        }

        private void OnLineLengthChanged(object sender, LineLengthChangeEventArgs e)
        {
            InvalidateLine(e.LineSegment.LineNumber);
        }

        private void OnLineCountChanged(object sender, LineCountChangeEventArgs e)
        {
            InvalidateAll();
        }

        private void OnLineDeleted(object sender, LineEventArgs e)
        {
            InvalidateAll();
        }

        private void OnFoldingsChanged(object sender, EventArgs e)
        {
            // Row counts do not change with folding, but the prefix sums do.
            prefixRowCount = -1;
        }

        private void InvalidateLine(int line)
        {
            rowStartsCache.Remove(line);
            prefixRowCount = -1;
        }

        private void CheckContext()
        {
            var width = wrapWidthProvider?.Invoke() ?? 0;
            var font = document.TextEditorProperties.FontContainer.RegularFont;
            if (width != cachedWidth || !ReferenceEquals(font, cachedFont))
            {
                cachedWidth = width;
                cachedFont = font;
                InvalidateAll();
            }
        }

        private int[] EnsurePrefix()
        {
            CheckContext();

            var n = lineManager.TotalNumberOfLines;
            if (prefixRowCount != n || prefixRows.Length < n + 1)
            {
                prefixRows = new int[n + 1];
                var total = 0;
                for (var i = 0; i < n; i++)
                {
                    prefixRows[i] = total;
                    if (document.FoldingManager.IsLineVisible(i))
                        total += GetRowCount(i);
                }
                prefixRows[n] = total;
                prefixRowCount = n;
            }

            return prefixRows;
        }
    }
}
