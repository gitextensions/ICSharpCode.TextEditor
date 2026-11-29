// <file>
//     <copyright see="prj:///doc/copyright.txt"/>
//     <license see="prj:///doc/license.txt"/>
//     <owner name="Mike Krüger" email="mike@icsharpcode.net"/>
//     <version>$Revision$</version>
// </file>

using System;
using System.Collections.Generic;
using System.Drawing;

namespace ICSharpCode.TextEditor
{
    /// <summary>
    ///     Contains brushes/pens for the text editor to speed up drawing. Re-Creation of brushes and pens
    ///     seems too costly.
    /// </summary>
    public class BrushRegistry
    {
        private static readonly Dictionary<Color, Brush> brushes = new Dictionary<Color, Brush>();
        private static readonly Dictionary<Color, Pen> pens = new Dictionary<Color, Pen>();
        private static readonly Dictionary<Color, Pen> dotPens = new Dictionary<Color, Pen>();

        private static readonly float[] dotPattern = {1, 1, 1, 1};

        public static Brush GetBrush(Color color) =>
            GetOrAdd(brushes, color, c => new SolidBrush(c));

        public static Pen GetPen(Color color) =>
            GetOrAdd(pens, color, c => new Pen(c));

        public static Pen GetDotPen(Color color) =>
            GetOrAdd(dotPens, color, c => new Pen(c) { DashPattern = dotPattern });

        private static T GetOrAdd<T>(Dictionary<Color, T> cache, Color color, Func<Color, T> create)
            where T : IDisposable
        {
            lock (cache)
            {
                if (cache.TryGetValue(color, out var item))
                {
                    return item;
                }

                // Creating the first brush or pen of a system color starts SystemEvents, which can dispatch
                // a paint on this thread that adds the same color while this call holds the lock.
                item = create(color);
                if (cache.TryAdd(color, item))
                {
                    return item;
                }

                item.Dispose();
                return cache[color];
            }
        }
    }
}