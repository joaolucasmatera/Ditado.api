using System.Data;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using DocSharp.Binary.DocFileFormat;
using DocSharp.Binary.OpenXmlLib;
using DocSharp.Binary.OpenXmlLib.WordprocessingML;
using DocSharp.Binary.StructuredStorage.Reader;
using DocSharp.Binary.WordprocessingMLMapping;

namespace Ditado.API.Importacao;

internal static class TabelaChamada
{
    internal const int LimiteLinhas = 1000;
    internal static readonly string[] CabecalhosNome = ["nome", "nome do aluno", "nome completo", "aluno"];
    internal static readonly string[] CabecalhosChamada =
        ["número da chamada", "numero da chamada", "número chamada", "numero chamada", "chamada", "nº da chamada", "n° da chamada", "nº chamada", "n° chamada"];

    internal static string NormalizarCabecalho(string cabecalho) =>
        cabecalho.Replace('_', ' ').Trim().ToLowerInvariant();

    internal static DataTable? LerWord(Stream arquivo, string extensao)
    {
        if (extensao == ".doc")
        {
            using var storage = new StructuredStorageReader(arquivo);
            using var convertido = new MemoryStream();
            using (var documento = WordprocessingDocument.Create(convertido, WordprocessingDocumentType.Document))
                Converter.Convert(new WordDocument(storage), documento);
            using var docx = new MemoryStream(convertido.ToArray());
            return LerDocx(docx);
        }
        return LerDocx(arquivo);
    }

    private static DataTable? LerDocx(Stream arquivo)
    {
        using var pacote = new ZipArchive(arquivo, ZipArchiveMode.Read, leaveOpen: true);
        var principal = pacote.GetEntry("word/document.xml")
            ?? throw new InvalidDataException("Documento Word sem conteúdo principal.");
        using var conteudo = principal.Open();
        using var leitor = XmlReader.Create(conteudo, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = 10_000_000
        });
        var raiz = XDocument.Load(leitor).Root;
        if (raiz is null) return null;
        var ns = raiz.Name.Namespace;
        if (ns.NamespaceName is not ("http://schemas.openxmlformats.org/wordprocessingml/2006/main"
            or "http://purl.oclc.org/ooxml/wordprocessingml/main")) return null;
        var corpo = raiz.Element(ns + "body");
        if (corpo is null) return null;

        foreach (var tabela in corpo.Elements(ns + "tbl"))
        {
            DataTable? dados = null;
            foreach (var linha in tabela.Elements(ns + "tr"))
            {
                var valores = linha.Elements(ns + "tc").Select(celula => LerCelula(celula, ns)).ToArray();
                if (dados is null)
                {
                    var cabecalhos = valores.Select(NormalizarCabecalho).ToArray();
                    if (cabecalhos.Any(CabecalhosNome.Contains) && cabecalhos.Any(CabecalhosChamada.Contains))
                        dados = CriarTabela(cabecalhos);
                    continue;
                }
                if (!valores.Any(valor => valor.Length > 0)) continue;

                var registro = dados.NewRow();
                for (var i = 0; i < Math.Min(dados.Columns.Count, valores.Length); i++)
                    registro[i] = valores[i];
                dados.Rows.Add(registro);
                if (dados.Rows.Count > LimiteLinhas) return dados;
            }
            if (dados is not null) return dados;
        }
        return null;
    }

    private static DataTable CriarTabela(string[] cabecalhos)
    {
        var dados = new DataTable();
        for (var i = 0; i < cabecalhos.Length; i++)
        {
            var cabecalho = cabecalhos[i];
            dados.Columns.Add(
                cabecalho.Length == 0 || dados.Columns.Contains(cabecalho) ? $"\u001F{i}" : cabecalho,
                typeof(string));
        }
        return dados;
    }

    private static string LerCelula(XElement celula, XNamespace ns) =>
        string.Join(" ", celula.Elements(ns + "p")
            .Select(paragrafo => string.Concat(paragrafo.Descendants(ns + "t").Select(texto => texto.Value)))).Trim();
}
