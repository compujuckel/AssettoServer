using System.Text;
using System.Text.RegularExpressions;
using IniParser;
using IniParser.Model;
using IniParser.Model.Configuration;
using IniParser.Parser;

namespace AssettoServer.Utils;

public partial class LaxIniDataParser() : IniDataParser(new IniParserConfiguration
{
    CommentRegex = IniCommentRegex
})
{
    [GeneratedRegex("^[;#](.*)")]
    private static partial Regex IniCommentRegex { get; }
}

public class LaxFileIniDataParser() : FileIniDataParser(new LaxIniDataParser())
{
    public new IniData ReadFile(string filePath) => base.ReadFile(filePath, Encoding.UTF8);
}
