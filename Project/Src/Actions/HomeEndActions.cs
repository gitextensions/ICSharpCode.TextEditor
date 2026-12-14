// <file>
//     <copyright see="prj:///doc/copyright.txt"/>
//     <license see="prj:///doc/license.txt"/>
//     <owner name="Mike Krüger" email="mike@icsharpcode.net"/>
//     <version>$Revision$</version>
// </file>

using ICSharpCode.TextEditor.Document;

namespace ICSharpCode.TextEditor.Actions
{
    public class Home : AbstractEditAction
    {
        public override void Execute(TextArea textArea)
        {
            var newPos = textArea.Caret.Position;
            bool jumpedIntoFolding;
            do
            {
                var curLine = textArea.Document.GetLineSegment(newPos.Y);
                var rowStart = textArea.TextView.GetCaretRowStartOffset(newPos.Y, newPos.X);

                if (textArea.TextEditorProperties.WordWrap && newPos.X > rowStart)
                {
                    // first jump to the start of the row
                    newPos.X = rowStart;
                }
                else if (TextUtilities.IsEmptyLine(textArea.Document, newPos.Y))
                {
                    if (newPos.X != 0)
                        newPos.X = 0;
                    else
                        newPos.X = curLine.Length;
                }
                else
                {
                    var firstCharOffset = TextUtilities.GetFirstNonWSChar(textArea.Document, curLine.Offset);
                    var firstCharColumn = firstCharOffset - curLine.Offset;

                    if (newPos.X == firstCharColumn)
                        newPos.X = 0;
                    else
                        newPos.X = firstCharColumn;
                }

                var foldings = textArea.Document.FoldingManager.GetFoldingsFromPosition(newPos.Y, newPos.X);
                jumpedIntoFolding = false;
                foreach (var foldMarker in foldings)
                    if (foldMarker.IsFolded)
                    {
                        newPos = new TextLocation(foldMarker.StartColumn, foldMarker.StartLine);
                        jumpedIntoFolding = true;
                        break;
                    }
            } while (jumpedIntoFolding);

            if (newPos != textArea.Caret.Position)
            {
                textArea.Caret.Position = newPos;
                textArea.SetDesiredColumn();
            }
        }
    }

    public class End : AbstractEditAction
    {
        public override void Execute(TextArea textArea)
        {
            var newPos = textArea.Caret.Position;
            bool jumpedIntoFolding;
            do
            {
                var curLine = textArea.Document.GetLineSegment(newPos.Y);
                if (textArea.TextEditorProperties.WordWrap)
                {
                    var rowEnd = textArea.TextView.GetCaretRowEndOffset(newPos.Y, newPos.X);
                    if (newPos.X < rowEnd)
                        newPos.X = rowEnd;
                    else
                        newPos.X = curLine.Length;
                }
                else
                {
                    newPos.X = curLine.Length;
                }

                var foldings = textArea.Document.FoldingManager.GetFoldingsFromPosition(newPos.Y, newPos.X);
                jumpedIntoFolding = false;
                foreach (var foldMarker in foldings)
                    if (foldMarker.IsFolded)
                    {
                        newPos = new TextLocation(foldMarker.EndColumn, foldMarker.EndLine);
                        jumpedIntoFolding = true;
                        break;
                    }
            } while (jumpedIntoFolding);

            if (newPos != textArea.Caret.Position)
            {
                textArea.Caret.Position = newPos;
                textArea.SetDesiredColumn();
            }
        }
    }

    public class MoveToStart : AbstractEditAction
    {
        public override void Execute(TextArea textArea)
        {
            if (textArea.Caret.Line != 0 || textArea.Caret.Column != 0)
            {
                textArea.Caret.Position = new TextLocation(column: 0, line: 0);
                textArea.SetDesiredColumn();
            }
        }
    }

    public class MoveToEnd : AbstractEditAction
    {
        public override void Execute(TextArea textArea)
        {
            var endPos = textArea.Document.OffsetToPosition(textArea.Document.TextLength);
            if (textArea.Caret.Position != endPos)
            {
                textArea.Caret.Position = endPos;
                textArea.SetDesiredColumn();
            }
        }
    }
}