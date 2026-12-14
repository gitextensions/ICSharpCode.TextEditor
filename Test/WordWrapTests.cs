// <file>
//     <copyright see="prj:///doc/copyright.txt"/>
//     <license see="prj:///doc/license.txt"/>
//     <owner name="Mike Krüger" email="mike@icsharpcode.net"/>
//     <version>$Revision$</version>
// </file>

using ICSharpCode.TextEditor.Document;
using NUnit.Framework;

namespace ICSharpCode.TextEditor.Tests
{
    [TestFixture]
    public class WordWrapTests
    {
        private sealed class TestDocument
        {
            public readonly DefaultDocument Document;
            public readonly VisualRowMapping RowMapping;
            public readonly DefaultTextEditorProperties Properties;
            public int WrapWidth = 100;

            public TestDocument()
            {
                Document = new DocumentFactory().CreateDocument() as DefaultDocument;
                RowMapping = Document.RowMapping;
                Properties = Document.TextEditorProperties as DefaultTextEditorProperties;
                Document.TextContent = "abc\nabcdef\nabcdefgh\n";
            }

            public void SetWrap(bool enabled)
            {
                Properties.WordWrap = enabled;
            }

            /// <summary>
            ///     Registers a fake row start provider: even lines get two rows
            ///     ([0, 5]), odd lines get a single row ([0]).
            /// </summary>
            public void RegisterFakeProvider()
            {
                RowMapping.SetMeasurementContext(
                    line => line.LineNumber % 2 == 0 ? new[] { 0, 5 } : new[] { 0 },
                    () => WrapWidth);
            }
        }

        [Test]
        public void TestWordWrapPropertyDefaultsToFalse()
        {
            var test = new TestDocument();
            Assert.AreEqual(expected: false, actual: test.Properties.WordWrap);
            Assert.AreEqual(expected: false, actual: test.RowMapping.WrapEnabled);
        }

        [Test]
        public void TestWrapOff_MappingIsIdenticalToLineManager()
        {
            var test = new TestDocument();
            test.RegisterFakeProvider();
            test.SetWrap(enabled: false);

            var lineManager = test.Document.LineManager;
            var n = test.Document.TotalNumberOfLines;

            for (var line = 0; line < n; line++)
            {
                // with wrap off and folding off, one row per line
                Assert.AreEqual(lineManager.GetVisibleLine(line), test.RowMapping.GetVisibleLine(line));
                Assert.AreEqual(lineManager.GetFirstLogicalLine(line), test.RowMapping.GetFirstLogicalLine(line));
                Assert.AreEqual(lineManager.GetLastLogicalLine(line), test.RowMapping.GetLastLogicalLine(line));
                Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowWithinLine(line));
                Assert.AreEqual(expected: 1, actual: test.RowMapping.GetRowCount(line));
                Assert.AreEqual(lineManager.GetVisibleLine(line), test.RowMapping.GetRowForPosition(line, column: 0));
            }

            Assert.AreEqual(lineManager.GetVisibleLine(n - 1) + 1, test.RowMapping.GetTotalRowCount());
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowWithinLine(visualLine: -1));
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowWithinLine(visualLine: int.MaxValue));
        }

        [Test]
        public void TestWrapOff_RowStartsAreAlwaysZero()
        {
            var test = new TestDocument();
            test.RegisterFakeProvider();
            test.SetWrap(enabled: false);

            var starts = test.RowMapping.GetRowStarts(line: 0);
            Assert.AreEqual(expected: 1, actual: starts.Length);
            Assert.AreEqual(expected: 0, actual: starts[0]);
        }

        [Test]
        public void TestWrapOn_PrefixMapping()
        {
            var test = new TestDocument();
            test.RegisterFakeProvider();
            test.SetWrap(enabled: true);

            // 4 lines (trailing empty line): even lines -> 2 rows, odd lines -> 1 row
            Assert.AreEqual(expected: 6, actual: test.RowMapping.GetTotalRowCount());
            Assert.AreEqual(expected: 2, actual: test.RowMapping.GetRowCount(line: 0));
            Assert.AreEqual(expected: 1, actual: test.RowMapping.GetRowCount(line: 1));
            Assert.AreEqual(expected: 2, actual: test.RowMapping.GetRowCount(line: 2));
            Assert.AreEqual(expected: 1, actual: test.RowMapping.GetRowCount(line: 3));

            // first row of each line
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetVisibleLine(logicalLine: 0));
            Assert.AreEqual(expected: 2, actual: test.RowMapping.GetVisibleLine(logicalLine: 1));
            Assert.AreEqual(expected: 3, actual: test.RowMapping.GetVisibleLine(logicalLine: 2));
            Assert.AreEqual(expected: 5, actual: test.RowMapping.GetVisibleLine(logicalLine: 3));
            // clamped to the total row count
            Assert.AreEqual(expected: 6, actual: test.RowMapping.GetVisibleLine(logicalLine: 4));
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetVisibleLine(logicalLine: -1));

            // row -> line
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetFirstLogicalLine(visualLine: 0));
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetFirstLogicalLine(visualLine: 1));
            Assert.AreEqual(expected: 1, actual: test.RowMapping.GetFirstLogicalLine(visualLine: 2));
            Assert.AreEqual(expected: 2, actual: test.RowMapping.GetFirstLogicalLine(visualLine: 3));
            Assert.AreEqual(expected: 2, actual: test.RowMapping.GetFirstLogicalLine(visualLine: 4));
            Assert.AreEqual(expected: 3, actual: test.RowMapping.GetFirstLogicalLine(visualLine: 5));
            // clamped to the last row
            Assert.AreEqual(expected: 3, actual: test.RowMapping.GetFirstLogicalLine(visualLine: 100));
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetFirstLogicalLine(visualLine: -1));

            // row-within-line
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowWithinLine(visualLine: 0));
            Assert.AreEqual(expected: 1, actual: test.RowMapping.GetRowWithinLine(visualLine: 1));
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowWithinLine(visualLine: 2));
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowWithinLine(visualLine: 3));
            Assert.AreEqual(expected: 1, actual: test.RowMapping.GetRowWithinLine(visualLine: 4));
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowWithinLine(visualLine: 5));
            // clamped, never out of range
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowWithinLine(visualLine: 100));
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowWithinLine(visualLine: -1));

            // last logical line of a row (one row == one line with folding off)
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetLastLogicalLine(visualLine: 1));
            Assert.AreEqual(expected: 1, actual: test.RowMapping.GetLastLogicalLine(visualLine: 2));
            Assert.AreEqual(expected: 2, actual: test.RowMapping.GetLastLogicalLine(visualLine: 4));
            Assert.AreEqual(expected: 3, actual: test.RowMapping.GetLastLogicalLine(visualLine: 5));
        }

        [Test]
        public void TestWrapOn_RoundTrip()
        {
            var test = new TestDocument();
            test.RegisterFakeProvider();
            test.SetWrap(enabled: true);

            var total = test.RowMapping.GetTotalRowCount();
            for (var row = 0; row < total; row++)
            {
                var line = test.RowMapping.GetFirstLogicalLine(row);
                Assert.AreEqual(expected: line, actual: test.RowMapping.GetLastLogicalLine(row));
                Assert.LessOrEqual(test.RowMapping.GetVisibleLine(line), row);
                Assert.LessOrEqual(row, test.RowMapping.GetVisibleLine(line + 1) - 1);
                Assert.AreEqual(row - test.RowMapping.GetVisibleLine(line), test.RowMapping.GetRowWithinLine(row));
            }
        }

        [Test]
        public void TestWrapOn_RowForPosition()
        {
            var test = new TestDocument();
            test.RegisterFakeProvider();
            test.SetWrap(enabled: true);

            // line 0: rows start at [0, 5] -> row 0 covers columns 0-4, row 1 covers 5+
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowForPosition(line: 0, column: 0));
            Assert.AreEqual(expected: 0, actual: test.RowMapping.GetRowForPosition(line: 0, column: 4));
            Assert.AreEqual(expected: 1, actual: test.RowMapping.GetRowForPosition(line: 0, column: 5));
            Assert.AreEqual(expected: 1, actual: test.RowMapping.GetRowForPosition(line: 0, column: 100));

            // line 1: single row [0]
            Assert.AreEqual(expected: 2, actual: test.RowMapping.GetRowForPosition(line: 1, column: 0));
            Assert.AreEqual(expected: 2, actual: test.RowMapping.GetRowForPosition(line: 1, column: 42));
        }

        [Test]
        public void TestWrapOn_CacheIsUsed()
        {
            var test = new TestDocument();
            var calls = 0;
            test.Document.TextContent = "abc\nabcdef\nabcdefgh\n";
            test.RowMapping.SetMeasurementContext(
                line =>
                {
                    calls++;
                    return new[] { 0, 5 };
                },
                () => test.WrapWidth);
            test.SetWrap(enabled: true);

            var first = test.RowMapping.GetRowStarts(line: 0);
            var second = test.RowMapping.GetRowStarts(line: 0);
            Assert.AreSame(first, second);
            Assert.AreEqual(expected: 1, actual: calls);
        }

        [Test]
        public void TestWrapOn_InvalidationOnWidthChange()
        {
            var test = new TestDocument();
            test.RowMapping.SetMeasurementContext(
                line => test.WrapWidth == 100
                    ? line.LineNumber % 2 == 0 ? new[] { 0, 5 } : new[] { 0 }
                    : line.LineNumber % 2 == 0 ? new[] { 0, 5, 9 } : new[] { 0 },
                () => test.WrapWidth);
            test.SetWrap(enabled: true);

            var before = test.RowMapping.GetRowStarts(line: 0);
            Assert.AreEqual(expected: 2, actual: before.Length);
            // 4 lines: 2 + 1 + 2 + 1 = 6 rows
            Assert.AreEqual(expected: 6, actual: test.RowMapping.GetTotalRowCount());

            test.WrapWidth = 200;
            var after = test.RowMapping.GetRowStarts(line: 0);
            // the provider is called again after the context change
            Assert.AreEqual(expected: 3, actual: after.Length);
            // 4 lines: 3 + 1 + 3 + 1 = 8 rows
            Assert.AreEqual(expected: 8, actual: test.RowMapping.GetTotalRowCount());
        }

        [Test]
        public void TestWrapOn_InvalidationOnDocumentChange()
        {
            var test = new TestDocument();
            test.RegisterFakeProvider();
            test.SetWrap(enabled: true);

            // 4 lines (trailing empty line): 2 + 1 + 2 + 1 = 6 rows
            Assert.AreEqual(expected: 6, actual: test.RowMapping.GetTotalRowCount());

            // append text to the last (odd) line and add a new (even) line -> 5 lines: 2 + 1 + 2 + 1 + 2 = 8 rows
            test.Document.Insert(test.Document.TextLength, "x\n");
            Assert.AreEqual(expected: 5, actual: test.Document.TotalNumberOfLines);
            Assert.AreEqual(expected: 8, actual: test.RowMapping.GetTotalRowCount());

            // remove the appended text again -> back to 4 lines / 6 rows
            test.Document.Remove(test.Document.TextLength - 2, length: 2);
            Assert.AreEqual(expected: 4, actual: test.Document.TotalNumberOfLines);
            Assert.AreEqual(expected: 6, actual: test.RowMapping.GetTotalRowCount());
        }

        [Test]
        public void TestWrapOn_InvalidationOnLineLengthChange()
        {
            var test = new TestDocument();
            var callCounts = new int[10];
            test.RowMapping.SetMeasurementContext(
                line =>
                {
                    if (line.LineNumber < callCounts.Length)
                        callCounts[line.LineNumber]++;
                    return line.LineNumber % 2 == 0 ? new[] { 0, 5 } : new[] { 0 };
                },
                () => test.WrapWidth);
            test.SetWrap(enabled: true);

            test.RowMapping.GetRowStarts(line: 0);
            Assert.AreEqual(expected: 1, actual: callCounts[0]);

            // changing the length of line 0 must invalidate its cache
            test.Document.Replace(offset: 0, length: 3, text: "abcdef");
            test.RowMapping.GetRowStarts(line: 0);
            Assert.AreEqual(expected: 2, actual: callCounts[0]);
        }

        [Test]
        public void TestWrapToggle_RoundTrip()
        {
            var test = new TestDocument();
            test.RegisterFakeProvider();

            test.SetWrap(enabled: true);
            var wrappedTotal = test.RowMapping.GetTotalRowCount();
            Assert.Greater(wrappedTotal, test.Document.TotalNumberOfLines);

            test.SetWrap(enabled: false);
            Assert.AreEqual(test.Document.TotalNumberOfLines, test.RowMapping.GetTotalRowCount());

            test.SetWrap(enabled: true);
            Assert.AreEqual(wrappedTotal, test.RowMapping.GetTotalRowCount());
        }
    }
}
