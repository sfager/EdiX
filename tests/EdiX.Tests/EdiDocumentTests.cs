using System.Text;
using EdiX.Generation;
using EdiX.Parsing;

namespace EdiX.Tests;

[TestFixture]
public class EdiDocumentTests
{
    [Test]
    public void TestEditSegment_WhenTargetSegmentExists_UpdatesSegmentAndLeavesOriginalUnchanged()
    {
        // Arrange
        var original = CreateX12Document();
        var address = new SegmentAddress(0, 0, 0);

        // Act
        var updated = original.EditSegment(address, editor => editor.SetElement(1, "ZZ"));

        // Assert
        Assert.That(updated, Is.Not.SameAs(original));
        Assert.That(updated.Interchange.Groups[0].Transactions[0].Segments[0].ElementValue(1), Is.EqualTo("ZZ"));
        Assert.That(original.Interchange.Groups[0].Transactions[0].Segments[0].ElementValue(1), Is.EqualTo("00"));
    }

    [Test]
    public void TestInsertSegmentBefore_WhenAddressIsValid_InsertsSegmentAndRenumbersPositions()
    {
        // Arrange
        var original = CreateX12Document();
        var tx = original.Interchange.Groups[0].Transactions[0];
        var address = new SegmentAddress(0, 0, 1);
        var segmentToInsert = tx.Segments[0];

        // Act
        var updated = original.InsertSegmentBefore(address, segmentToInsert);
        var updatedSegments = updated.Interchange.Groups[0].Transactions[0].Segments;

        // Assert
        Assert.That(updatedSegments.Length, Is.EqualTo(3));
        Assert.That(updatedSegments[0].Id, Is.EqualTo("BEG"));
        Assert.That(updatedSegments[1].Id, Is.EqualTo("BEG"));
        Assert.That(updatedSegments[2].Id, Is.EqualTo("REF"));
        Assert.That(updatedSegments.Select(s => s.Position), Is.EqualTo(new[] { 0, 1, 2 }));
        Assert.That(tx.Segments.Length, Is.EqualTo(2));
    }

    [Test]
    public void TestRemoveSegment_WhenTargetSegmentExists_RemovesSegmentAndRenumbersPositions()
    {
        // Arrange
        var original = CreateX12Document();

        // Act
        var updated = original.RemoveSegment(new SegmentAddress(0, 0, 0));
        var updatedSegments = updated.Interchange.Groups[0].Transactions[0].Segments;

        // Assert
        Assert.That(updatedSegments.Length, Is.EqualTo(1));
        Assert.That(updatedSegments[0].Id, Is.EqualTo("REF"));
        Assert.That(updatedSegments[0].Position, Is.EqualTo(0));
        Assert.That(original.Interchange.Groups[0].Transactions[0].Segments.Length, Is.EqualTo(2));
    }

    [Test]
    public void TestEditSegment_WhenAddressIsInvalid_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var document = CreateX12Document();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            document.EditSegment(new SegmentAddress(3, 0, 0), _ => { }));
    }

    [Test]
    public void TestEditInterchangeHeader_WhenUsingX12EditorOnEdifactDocument_ThrowsInvalidOperationException()
    {
        // Arrange
        var document = CreateEdifactDocument();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            document.EditInterchangeHeader((EdiX.X12.X12InterchangeHeaderEditor editor) => editor.SetSenderId("NEW-SENDER")));
    }

    [Test]
    public void TestParse_WhenDialectPrefixesAreValid_DetectsX12AndEdifactDialects()
    {
        // Arrange

        // Act
        var x12 = EdiDocument.Parse(ValidX12);
        var edifact = EdiDocument.Parse(ValidEdifact);

        // Assert
        Assert.That(x12.Interchange.Dialect, Is.EqualTo(EdiDialect.X12));
        Assert.That(edifact.Interchange.Dialect, Is.EqualTo(EdiDialect.Edifact));
    }

    [Test]
    public void TestParse_WhenPrefixIsUnknown_ThrowsEdiParseException()
    {
        // Arrange

        // Act & Assert
        Assert.Throws<EdiParseException>(() => EdiDocument.Parse("NOT-AN-EDI-DOCUMENT"));
    }

    [Test]
    public void TestTryParse_WhenPrefixIsUnknown_ReturnsErrorsAndFallbackDocument()
    {
        // Arrange

        // Act
        var result = EdiDocument.TryParse("NOT-AN-EDI-DOCUMENT");

        // Assert
        Assert.That(result.HasErrors, Is.True);
        Assert.That(result.Document.Interchange.Dialect, Is.EqualTo(EdiDialect.X12));
        Assert.That(result.Document.Interchange.HeaderSegment.Id, Is.EqualTo("ISA"));
        Assert.That(result.Document.Interchange.TrailerSegment.Id, Is.EqualTo("IEA"));
    }

    [Test]
    public async Task TestParse_WhenUsingStreamAndAsyncVariants_ProducesEquivalentDocuments()
    {
        // Arrange
        var text = ValidX12;
        var expected = EdiDocument.Parse(text);

        using var streamForSync = new MemoryStream(Encoding.UTF8.GetBytes(text));
        using var streamForAsync = new MemoryStream(Encoding.UTF8.GetBytes(text));

        // Act
        var fromStream = EdiDocument.Parse(streamForSync);
        var fromAsync = await EdiDocument.ParseAsync(streamForAsync);

        // Assert
        Assert.That(EdiDocument.AreEquivalent(expected, fromStream), Is.True);
        Assert.That(EdiDocument.AreEquivalent(expected, fromAsync), Is.True);
    }

    [Test]
    public void TestAreEquivalent_WhenSegmentValueDiffers_ReturnsFalse()
    {
        // Arrange
        var original = EdiDocument.Parse(ValidX12);
        var reparsed = EdiDocument.Parse(ValidX12);
        var modified = reparsed.EditSegment(new SegmentAddress(0, 0, 0), editor => editor.SetElement(1, "DIFF"));

        // Act

        // Assert
        Assert.That(EdiDocument.AreEquivalent(original, reparsed), Is.True);
        Assert.That(EdiDocument.AreEquivalent(original, modified), Is.False);
    }

    [Test]
    public async Task TestWriteMethods_WhenWritingDocument_ProducesParseableEquivalentOutput()
    {
        // Arrange
        var document = CreateEdifactDocument();

        // Act
        using var syncStream = new MemoryStream();
        document.WriteTo(syncStream);
        var syncText = Encoding.UTF8.GetString(syncStream.ToArray());

        using var asyncStream = new MemoryStream();
        await document.WriteToAsync(asyncStream);
        var asyncText = Encoding.UTF8.GetString(asyncStream.ToArray());
        var toEdiStringText = document.ToEdiString();
        var normalizedSync = NormalizeEdiText(syncText);
        var normalizedAsync = NormalizeEdiText(asyncText);
        var normalizedToEdi = NormalizeEdiText(toEdiStringText);

        // Assert
        Assert.That(normalizedSync, Does.Contain("UNB+"));
        Assert.That(normalizedAsync, Does.Contain("UNB+"));
        Assert.That(normalizedToEdi, Does.Contain("UNB+"));
        Assert.That(normalizedSync, Does.Contain("UNZ+"));
        Assert.That(normalizedAsync, Does.Contain("UNZ+"));
        Assert.That(normalizedToEdi, Does.Contain("UNZ+"));
        Assert.That(normalizedSync, Is.EqualTo(normalizedAsync));
        Assert.That(normalizedSync, Is.EqualTo(normalizedToEdi));
    }

    private static EdiDocument CreateX12Document()
    {
        return EdiDocument.Parse(ValidX12);
    }

    private static EdiDocument CreateEdifactDocument()
    {
        var builder = EdiDocument.CreateBuilder(EdiDialect.Edifact, new EdiInterchangeOptions
        {
            Dialect = EdiDialect.Edifact,
            SenderIdentification = "SENDER",
            RecipientIdentification = "RECEIVER"
        });

        builder.AddTransaction("ORDERS:D:96A:UN", tx => tx
            .AddSegment("BGM", "220", "PO123", "9"));

        return builder.Build();
    }

    private const string ValidX12 =
        "ISA*00*          *00*          *ZZ*SENDERID       *ZZ*RECEIVERID     *240101*1200*^*00501*000000001*0*P*:~" +
        "GS*PO*SENDER*RECEIVER*20240101*1200*1*X*004010~" +
        "ST*850*0001~" +
        "BEG*00*SA*PO123~" +
        "REF*IA*12345~" +
        "SE*4*0001~" +
        "GE*1*1~" +
        "IEA*1*000000001~";

    private const string ValidEdifact =
        "UNB+UNOB:1+SENDER:1+RECEIVER:1+240101:1200+1'" +
        "UNH+1+ORDERS:D:96A:UN'" +
        "BGM+220+PO123+9'" +
        "UNT+3+1'" +
        "UNZ+1+1'";

    private static string NormalizeEdiText(string text) =>
        text.TrimStart('\uFEFF');
}
