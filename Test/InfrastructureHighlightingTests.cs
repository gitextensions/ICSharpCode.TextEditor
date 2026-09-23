using System;
using System.Drawing;
using System.Linq;
using ICSharpCode.TextEditor.Document;
using NUnit.Framework;

namespace ICSharpCode.TextEditor.Tests
{
    [TestFixture]
    public class InfrastructureHighlightingTests
    {
        [TestCase("test.sh", "if true; then\nfi", "if", "Blue")]
        [TestCase("test.sh", "# if $HOME", "if", "Green")]
        [TestCase("test.sh", "echo '# literal $HOME'", "$HOME", "Maroon")]
        [TestCase("test.sh", "echo \"hello ${USER}\"", "USER", "Purple")]
        [TestCase("test.sh", "echo \"hello $USER\"", "USER", "Purple")]
        [TestCase("test.sh", "echo \"first\nsecond\"", "second", "Maroon")]
        [TestCase("test.sh", "echo foo#bar", "bar", null)]
        [TestCase("test.sh", "echo \\#literal", "literal", null)]
        [TestCase("test.sh", "echo '$HOME'\nexport X=1", "export", "Blue")]
        [TestCase("test.tf", "resource \"example\" \"test\" {}", "resource", "Blue")]
        [TestCase("test.tf", "enabled = true", "true", "Blue")]
        [TestCase("test.tf", "count = 42", "42", "Red")]
        [TestCase("test.tf", "# resource", "resource", "Green")]
        [TestCase("test.tf", "// resource", "resource", "Green")]
        [TestCase("test.tf", "/* first\nresource */\noutput \"x\" {}", "resource", "Green")]
        [TestCase("test.tf", "/* first\nresource */\noutput \"x\" {}", "output", "Blue")]
        [TestCase("test.tf", "value = \"https://example/#fragment\"", "fragment", "Maroon")]
        [TestCase("test.tf", "value = \"hello ${var.name}!\"", "var", "Purple")]
        [TestCase("test.tf", "value = \"hello ${var.name}!\"", "!", "Maroon")]
        [TestCase("test.tf", "value = \"$${literal}\"", "literal", "Maroon")]
        [TestCase("test.tftpl", "# resource true 123", "resource", null)]
        [TestCase("test.tftpl", "# resource true 123", "123", null)]
        [TestCase("test.tftpl", "Hello ${name}!", "name", "Purple")]
        [TestCase("test.tftpl", "Hello ${name}!", "!", null)]
        [TestCase("test.tftpl", "%{ if enabled }yes%{ endif }", "if", "Blue")]
        [TestCase("test.tftpl", "%{ for item in items ~}\n${item}\n%{ endfor }", "endfor", "Blue")]
        [TestCase("test.tftpl", "$${literal} %%{literal}", "literal", null)]
        [TestCase("test.tftpl", "${jsonencode({ key = \"value\" })} tail", "value", "Maroon")]
        [TestCase("test.tftpl", "${jsonencode({ key = \"value\" })} tail", "tail", null)]
        [TestCase("Dockerfile", "FROM alpine AS build", "FROM", "Blue")]
        [TestCase("Dockerfile", "from alpine", "from", "Blue")]
        [TestCase("Dockerfile", "  # syntax=docker/dockerfile:1", "syntax", "Green")]
        [TestCase("Dockerfile", "RUN echo #literal", "literal", null)]
        [TestCase("Dockerfile", "ENV HOME=\"/home/${USER}\"", "USER", "Purple")]
        [TestCase("Dockerfile", "CMD [\"echo\", \"hello\"]", "hello", "Maroon")]
        public void Colors_representative_tokens(string filename, string text, string token, string colorName)
        {
            IDocument document = new DocumentFactory().CreateDocument();
            document.HighlightingStrategy = HighlightingManager.Manager.FindHighlighterForFile(filename);
            document.TextContent = text;
            document.HighlightingStrategy.MarkTokens(document);

            int offset = text.IndexOf(token, StringComparison.Ordinal);
            Assert.That(offset, Is.GreaterThanOrEqualTo(0));
            var line = document.GetLineSegmentForOffset(offset);
            var word = line.Words.Single(w => w.Type == TextWordType.Word
                && w.Offset <= offset - line.Offset && w.Offset + w.Length > offset - line.Offset);
            Color actual = word.Color;
            Color expected = colorName == null ? SystemColors.WindowText : Color.FromName(colorName);
            Assert.That(actual.ToArgb(), Is.EqualTo(expected.ToArgb()), $"Token '{token}' in {filename}");
        }
    }
}
