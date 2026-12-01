using System.Drawing;
using System.Linq;
using ICSharpCode.TextEditor.Document;
using NUnit.Framework;

namespace ICSharpCode.TextEditor.Tests
{
    [TestFixture]
    public class FSharpHighlightingTests
    {
        private static readonly int Keyword = Color.Blue.ToArgb();
        private static readonly int Comment = Color.Green.ToArgb();
        private static readonly int Str = Color.Maroon.ToArgb();
        private static readonly int Directive = Color.Sienna.ToArgb();
        private static readonly int TypeName = ColorTranslator.FromHtml("#008b8b").ToArgb();
        private static readonly int FunctionName = ColorTranslator.FromHtml("#74531f").ToArgb();

        private IDocument document;

        [SetUp]
        public void Init()
        {
            document = new DocumentFactory().CreateDocument();
            document.HighlightingStrategy = HighlightingManager.Manager.FindHighlighter("F#");
        }

        private int ColorOf(string code, string word, int occurrence = 0)
        {
            document.TextContent = code;
            document.HighlightingStrategy.MarkTokens(document);
            var words = document.LineSegmentCollection
                .SelectMany(line => line.Words)
                .Where(w => !w.IsWhiteSpace && w.Word == word)
                .ToList();
            Assert.That(words.Count, Is.GreaterThan(occurrence), $"'{word}' not found as a word in: {code}");
            return words[occurrence].Color.ToArgb();
        }

        private bool IsDefault(string code, string word, int occurrence = 0)
        {
            var color = ColorOf(code, word, occurrence);
            return color != Keyword && color != Comment && color != Str && color != TypeName && color != FunctionName;
        }

        [Test]
        public void Multiplication_operator_is_not_a_comment()
        {
            const string code = "let product = List.fold (*) 1 xs";
            Assert.AreEqual(Keyword, ColorOf(code, "let"));
            Assert.IsTrue(IsDefault(code, "xs"));
        }

        [Test]
        public void Block_comments_nest()
        {
            const string code = "(* outer (* inner *) still *) let x = 1";
            Assert.AreEqual(Comment, ColorOf(code, "still"));
            Assert.AreEqual(Keyword, ColorOf(code, "let"));
        }

        [Test]
        public void Quotes_in_comments_do_not_hide_the_comment_end()
        {
            Assert.AreEqual(Keyword, ColorOf("(* The \"foo\n   bar\" thing *)\nlet x = 1", "let"));
            Assert.AreEqual(Keyword, ColorOf("(* char '\"' here *)\nlet x = 1", "let"));
        }

        [Test]
        public void Quote_char_does_not_open_a_string()
        {
            const string code = "let q = '\"' in let x = 1";
            Assert.AreEqual(Keyword, ColorOf(code, "let", 1));
        }

        [Test]
        public void Escaped_chars_end_at_their_quote()
        {
            Assert.AreEqual(Keyword, ColorOf("let q = '\\\"' in let x = 1", "let", 1));
            Assert.AreEqual(Keyword, ColorOf("let q = '\\'' in let x = 1", "let", 1));
            Assert.AreEqual(Keyword, ColorOf("let q = '\\\\' in let x = 1", "let", 1));
        }

        [Test]
        public void Type_variables_are_not_strings()
        {
            const string code = "let f (x: 'a) : 'b list = g x";
            Assert.AreEqual(TypeName, ColorOf(code, "list"));
        }

        [Test]
        public void Interpolated_and_verbatim_strings()
        {
            Assert.AreEqual(Str, ColorOf("let s = $\"a {x} b\" in let y = 1", "b"));
            Assert.AreEqual(Keyword, ColorOf("let s = $\"a {x} b\" in let y = 1", "let", 1));
            Assert.AreEqual(Keyword, ColorOf("let s = $@\"C:\\\" in let y = 1", "let", 1));
            Assert.AreEqual(Keyword, ColorOf("let s = @$\"C:\\\" in let y = 1", "let", 1));
            Assert.AreEqual(Keyword, ColorOf("let s = $\"\"\"a \"b\" {x}\"\"\" in let y = 1", "let", 1));
            Assert.AreEqual(Str, ColorOf("let s = \"\"\"a \"b\" c\"\"\"", "c"));
        }

        [Test]
        public void Directives_color_the_line()
        {
            const string code = "#if DEBUG\nlet x = 1\n#endif";
            Assert.AreEqual(Directive, ColorOf(code, "DEBUG"));
            Assert.AreEqual(Keyword, ColorOf(code, "let"));
            Assert.AreEqual(Str, ColorOf("#r \"nuget: FSharp.Data\"", "nuget:"));
        }

        [Test]
        public void Flexible_type_hash_is_not_a_directive()
        {
            Assert.AreEqual(Keyword, ColorOf("let f (xs: #seq<int>) = xs", "seq"));
        }

        [Test]
        public void Function_names_before_parentheses()
        {
            Assert.AreEqual(FunctionName, ColorOf("let add (x: int) (y: int) = x + y", "add"));
            Assert.AreEqual(FunctionName, ColorOf("List.map (fun x -> x) xs", "map"));
        }

        [Test]
        public void Operators_before_parentheses_keep_the_text_color()
        {
            const string code = "let x = (1, ((2)))";
            Assert.AreNotEqual(FunctionName, ColorOf(code, "="));
            Assert.AreNotEqual(FunctionName, ColorOf(code, ","));
            Assert.AreNotEqual(FunctionName, ColorOf(code, "(", 1));
        }

        [Test]
        public void Type_declarations()
        {
            Assert.AreEqual(TypeName, ColorOf("type Shape =", "Shape"));
            Assert.AreEqual(TypeName, ColorOf("exception ParseError of string", "ParseError"));
        }

        [Test]
        public void Attributes()
        {
            const string code = "[<Obsolete(\"old\")>] let x = 1";
            Assert.AreEqual(TypeName, ColorOf(code, "Obsolete"));
            Assert.AreEqual(Str, ColorOf(code, "old"));
            Assert.AreEqual(Keyword, ColorOf(code, "let"));
        }

        [Test]
        public void Attribute_strings_ending_in_backslash_end_the_attribute()
        {
            Assert.AreEqual(Keyword, ColorOf("[<DllImport(@\"C:\\dir\\\")>]\nlet x = 1", "let"));
            Assert.AreEqual(Keyword, ColorOf("[<Description(\"\"\"a\\\"\"\")>]\nlet x = 1", "let"));
            Assert.AreEqual(Keyword, ColorOf("[<Foo('\"')>]\nlet x = 1", "let"));
        }

        [Test]
        public void Attributes_continue_on_the_next_line()
        {
            const string code = "[<DllImport(\"kernel32\",\n    SetLastError = true)>]\nlet x = 1";
            Assert.AreEqual(TypeName, ColorOf(code, "SetLastError"));
            Assert.AreEqual(Keyword, ColorOf(code, "let"));
        }

        [TestCase("1_000_000")]
        [TestCase("1_000_000L")]
        [TestCase("0xFF_FF")]
        [TestCase("1_000.5")]
        [TestCase("0b1010_1010uy")]
        [TestCase("0o17")]
        [TestCase("42uy")]
        [TestCase("7s")]
        [TestCase("1.5e-3f")]
        [TestCase("1e1_000")]
        [TestCase("1.5e-3_000")]
        [TestCase("0xFFuy")]
        [TestCase("10I")]
        public void Numbers_are_one_word(string number)
        {
            Assert.AreEqual(Color.DarkBlue.ToArgb(), ColorOf($"let n = {number}", number));
        }

        [Test]
        public void A_word_after_a_number_is_not_a_suffix()
        {
            const string code = "let n = 1foo";
            Assert.AreEqual(Color.DarkBlue.ToArgb(), ColorOf(code, "1"));
            Assert.AreNotEqual(Color.DarkBlue.ToArgb(), ColorOf(code, "foo"));
        }

        [TestCase("F#")]
        [TestCase("C#")]
        public void Member_access_after_a_number_is_not_a_suffix(string language)
        {
            document.HighlightingStrategy = HighlightingManager.Manager.FindHighlighter(language);
            const string code = "var s = 1.ToString() + 10UL.ToString();";
            Assert.AreNotEqual(ColorOf(code, "1."), ColorOf(code, "ToString"));
            Assert.AreEqual(ColorOf(code, "1."), ColorOf(code, "10UL"));
        }

        [Test]
        public void Keywords_and_former_reserved_words()
        {
            Assert.AreEqual(Keyword, ColorOf("let inline f x = x lxor 1", "inline"));
            Assert.AreEqual(Keyword, ColorOf("let inline f x = x lxor 1", "lxor"));
            Assert.AreEqual(Keyword, ColorOf("member public x.Y = 1", "public"));
            Assert.IsTrue(IsDefault("let method = object", "method"));
            Assert.IsTrue(IsDefault("let method = object", "object"));
        }
    }
}
