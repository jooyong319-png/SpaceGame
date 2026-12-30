// From the repository root: dotnet run --project tools/release-text -- game/Assets/_Project <new folder>
// Work from syntax trees, never copy source files, comments, saves or build logs into the review material.
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if (args.Length != 2) throw new ArgumentException("Expected the _Project path and a new output folder.");
string root = Path.GetFullPath(args[0]), output = Path.GetFullPath(args[1]);
if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
    throw new IOException("Use a new or empty folder.");
var scriptRoot = Path.Combine(root, "Scripts", "Orbit");
var dict = new Dictionary<string, string>();
string Unescape(string text) => text.Replace("\\n", "\n").Replace("\\t", "\t");
foreach (var row in File.ReadLines(Path.Combine(root, "Resources", "loc_en.txt")))
{
    if (row.Length < 2 || row[0] == '#' && !char.IsDigit(row[1])) continue;
    var fields = row.Split('\t', 2);
    if (fields.Length == 2 && fields.All(s => s.Length > 0)) dict[Unescape(fields[0])] = Unescape(fields[1]);
}
static bool Korean(string s) => s.Any(c => c is >= '가' and <= '힣' or >= 'ㄱ' and <= 'ㅣ');
static string? Literal(ExpressionSyntax? e) =>
    e is LiteralExpressionSyntax lit && lit.IsKind(SyntaxKind.StringLiteralExpression) ? lit.Token.ValueText : null;
var seen = new HashSet<string>();
var matched = new HashSet<string>();
var rows = new SortedDictionary<string, List<string>>();
static string Flat(string s) => s.Replace("\r", "").Replace("\n", "\\n").Replace('\t',' ');
void Add(string section, string label, string ko, string en)
{
    if (!rows.TryGetValue(section, out var list)) rows[section] = list = new();
    list.Add($"{list.Count+1:0000}\t{Flat(label)}\t{Flat(ko)}\t{Flat(en)}");
}
foreach (var file in Directory.EnumerateFiles(scriptRoot,"*.cs",SearchOption.AllDirectories).Order(StringComparer.Ordinal))
{
    string name = Path.GetFileNameWithoutExtension(file);
    var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file));
    var errors = tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
    if (errors.Count > 0) throw new InvalidDataException($"{name} {errors[0]}");
    var syntax = tree.GetRoot();
    var done = new HashSet<int>();
    void Pair(string section,string label,ExpressionSyntax? left,ExpressionSyntax? right)
    {
        if (Literal(left) is not string ko || Literal(right) is not string en || !Korean(ko) || Korean(en)) return;
        Add(section,label,ko,en);
        done.Add(left!.SpanStart);
        if (dict.TryGetValue(ko,out var mapped) && mapped == en) matched.Add(ko);
    }
    if (name is "DockLines" or "SeoDiary")
    {
        foreach (var tuple in syntax.DescendantNodes().OfType<TupleExpressionSyntax>())
        {
            var a = tuple.Arguments.Select(arg=>arg.Expression).ToArray();
            if (name == "SeoDiary" && a.Length == 4)
            {
                Pair("02-서PD일기", $"{Literal(a[0])} / {Literal(a[1])}", a[2],a[3]);
                done.Add(a[0].SpanStart);
            }
            if (name=="DockLines" && a.Length is 2 or 3 && tuple.Parent is AssignmentExpressionSyntax entry)
            {
                string key = entry.Left.ToString().Trim('[',']','"');
                var who = a.Length==3 ? Literal(a[0]) : "청소부";
                Pair("01-조종석대화", $"{(key=="Briefing"?"I01":key)} · {who}", a[^2],a[^1]);
                if (a.Length==3) done.Add(a[0].SpanStart);
            }
        }
    }
    foreach (var group in syntax.DescendantNodes().OfType<VariableDeclaratorSyntax>()
                 .Where(v => v.Initializer?.Value is InitializerExpressionSyntax)
                 .GroupBy(v => v.Ancestors().First(n => n is BlockSyntax or TypeDeclarationSyntax)))
    {
        var arrays = group.ToDictionary(v=>v.Identifier.ValueText,
            v=>((InitializerExpressionSyntax)v.Initializer!.Value).Expressions);
        foreach (var (key, ko) in arrays)
        {
            string? other = key switch { "ko"=>"en", "Ko"=>"En", "WeatherKo"=>"WeatherEn", _=>null };
            if (other==null || !arrays.TryGetValue(other,out var en)) continue;
            if (ko.Count!=en.Count) throw new InvalidDataException($"Language table lengths differ in {name}");
            for(int i=0; i<ko.Count; i++) Pair("06-뉴스와성장정보",name,ko[i],en[i]);
        }
    }
    foreach (var creation in syntax.DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
    {
        if (creation.ArgumentList is not { } argsList) continue;
        var a = argsList.Arguments;
        if (creation.Type.ToString()=="Remark" && a.Count==3)
        {
            string who = a[0].Expression is MemberAccessExpressionSyntax m ? m.Name.Identifier.ValueText : "시청자";
            Pair("03-방송채팅",who,a[1].Expression,a[2].Expression);
        }
        if (creation.Type.ToString()=="Keepsake" && a.Count>=5)
        {
            Pair("07-장식과획득조건","장식",a[0].Expression,a[1].Expression);
            if (a.Count==7) Pair("07-장식과획득조건","획득 조건",a[5].Expression,a[6].Expression);
        }
        if (creation.Type.ToString()=="PatrolAttack" && a.Count==5)
            Pair("06-뉴스와성장정보","보스 공격",a[3].Expression,a[4].Expression);
    }
    foreach (var call in syntax.DescendantNodes().OfType<InvocationExpressionSyntax>())
    {
        var a = call.ArgumentList.Arguments;
        if (a.Count == 2 && call.Expression.ToString().Split('.').Last() is "UiText" or "ReadoutText")
            Pair("04-화면문구",name,a[0].Expression,a[1].Expression);
    }
    foreach (var choice in syntax.DescendantNodes().OfType<ConditionalExpressionSyntax>())
        if (choice.Condition.ToString() is "Loc.En" or "en" or "english")
            Pair("04-화면문구",name,choice.WhenFalse,choice.WhenTrue);
    foreach (var t in syntax.DescendantTokens())
    {
        if (!t.IsKind(SyntaxKind.StringLiteralToken) && !t.IsKind(SyntaxKind.InterpolatedStringTextToken)) continue;
        var ko = t.ValueText;
        if (done.Contains(t.SpanStart) || !Korean(ko) || !seen.Add(ko)) continue;
        if (dict.TryGetValue(ko,out var en))
        {
            matched.Add(ko);
            Add("05-번역표와일치",name,ko,en);
        }
        else Add("검토용-조합문구와기타",name,ko,"");
    }
}
// A table entry may be old, or it may be looked up by a dynamically constructed key.
foreach (var p in dict)
    if (!matched.Contains(p.Key)) Add("검토용-미대조번역표","번역표",p.Key,p.Value);
foreach (var part in new[]{"01-조종석대화","02-서PD일기","03-방송채팅","04-화면문구","05-번역표와일치"})
    if (!rows.ContainsKey(part)) throw new InvalidDataException($"No rows extracted for {part}.");
Directory.CreateDirectory(output);
foreach (var (key,list) in rows)
{
    string prefix=key.StartsWith("검토용") ? "대조 필요 · 조합 전 문자열, 개발용 또는 과거 문구가 포함될 수 있음\n" : "";
    File.WriteAllLines(Path.Combine(output,key+".txt"),new[]{prefix+"번호\t구분\t한국어\tEnglish"}.Concat(list), new UTF8Encoding(true));
    Console.WriteLine($"{key} {list.Count}");
}
