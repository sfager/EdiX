using System.Collections.Immutable;
using EdiX.Parsing;
using EdiX.Definition;
using EdiX.Validation;

namespace EdiX.Tests;

[TestFixture]
public class EdiValidationTests
{
    [Test]
    public void TestValidate_WhenX12IsValid_ReturnsNoErrors()
    {
        // Arrange
        var document = EdiDocument.Parse(ValidX12);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions()).Validate(document);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Errors, Is.Empty);
    }

    [Test]
    public void TestValidate_WhenX12HasMismatchedIeaControlNumber_ReturnsIsaIeaMismatchError()
    {
        // Arrange
        var text = ValidX12.Replace("IEA*1*000000001~", "IEA*1*000000002~");
        var document = EdiDocument.Parse(text);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions()).Validate(document);

        // Assert
        Assert.That(result.Errors.Any(e => e.Code == "X12-ISA-004"), Is.True);
    }

    [Test]
    public void TestValidate_WhenX12HasWrongGeTransactionCount_ReturnsGe003Error()
    {
        // Arrange
        var text = ValidX12.Replace("GE*1*1~", "GE*2*1~");
        var document = EdiDocument.Parse(text);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions()).Validate(document);

        // Assert
        Assert.That(result.Errors.Any(e => e.Code == "X12-GS-003"), Is.True);
    }

    [Test]
    public void TestValidate_WhenX12HasWrongSeSegmentCount_ReturnsSt003Error()
    {
        // Arrange
        var text = ValidX12.Replace("SE*4*0001~", "SE*5*0001~");
        var document = EdiDocument.Parse(text);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions()).Validate(document);

        // Assert
        Assert.That(result.Errors.Any(e => e.Code == "X12-ST-003"), Is.True);
    }

    [Test]
    public void TestValidate_WhenEdifactIsValid_ReturnsNoErrors()
    {
        // Arrange
        var document = EdiDocument.Parse(ValidEdifact);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions()).Validate(document);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Errors, Is.Empty);
    }

    [Test]
    public void TestValidate_WhenEdifactHasMismatchedUnzControlReference_ReturnsUnb002Error()
    {
        // Arrange
        var text = ValidEdifact.Replace("UNZ+1+1'", "UNZ+1+2'");
        var document = EdiDocument.Parse(text);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions()).Validate(document);

        // Assert
        Assert.That(result.Errors.Any(e => e.Code == "EDI-UNB-002"), Is.True);
    }

    [Test]
    public void TestValidate_WhenNoDefinitionRegistered_ReturnsDefinition001WarningAndStaysValid()
    {
        // Arrange
        var document = EdiDocument.Parse(ValidX12);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions()).Validate(document);

        // Assert
        Assert.That(result.Warnings.Any(e => e.Code == "DEFINITION-001"), Is.True);
        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void TestValidate_WhenDefinitionMissingMandatorySegment_ReturnsDefinition002Error()
    {
        // Arrange
        var definitionKey = EdiDefinitionKey.ForX12("850", "004", "010");
        var definition = new EdiTransactionDefinition(
            key: definitionKey,
            description: "Purchase Order",
            loops: ImmutableArray<EdiLoopDefinition>.Empty,
            segments: ImmutableArray.Create(
                new EdiSegmentDefinition("BEG", "Beginning Segment", EdiUsage.Mandatory, 1, ImmutableArray<EdiElementDefinition>.Empty),
                new EdiSegmentDefinition("N1", "Name", EdiUsage.Mandatory, 1, ImmutableArray<EdiElementDefinition>.Empty)));

        var registry = new EdiDefinitionRegistry().WithDefinition(definition);
        var document = EdiDocument.Parse(ValidX12, new EdiParseOptions { DefinitionRegistry = registry });

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions { DefinitionRegistry = registry }).Validate(document);

        // Assert
        Assert.That(result.Errors.Any(e => e.Code == "DEFINITION-002" && e.SegmentId == "N1"), Is.True);
    }

    [Test]
    public void TestValidate_WhenValidDatesRuleReceivesInvalidDate_ReturnsDate001Error()
    {
        // Arrange
        var document = CreateX12WithDtm("20241399");

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions
        {
            Rules = new[] { EdiSemanticRules.ValidDates("CCYYMMDD") }
        }).Validate(document);

        // Assert
        Assert.That(result.Errors.Any(e => e.Code == "DATE-001"), Is.True);
    }

    [Test]
    public void TestValidate_WhenValidDatesRuleReceivesValidDate_ReturnsNoSemanticErrors()
    {
        // Arrange
        var document = CreateX12WithDtm("20240101");

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions
        {
            Rules = new[] { EdiSemanticRules.ValidDates("CCYYMMDD") }
        }).Validate(document);

        // Assert
        Assert.That(result.ErrorsByLayer.ContainsKey(EdiValidationLayer.Semantic), Is.False);
    }

    [Test]
    public void TestValidate_WhenRuleScopedToDifferentTransactionType_SkipsRule()
    {
        // Arrange
        var document = CreateX12WithDtm("20241399");
        var rule = new TransactionTypeScopedRule("999");

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions
        {
            Rules = new IEdiValidationRule[] { rule }
        }).Validate(document);

        // Assert
        Assert.That(result.Errors.Any(e => e.Code == "SCOPED-001"), Is.False);
    }

    [Test]
    public void TestValidate_WhenErrorsAreProduced_GroupsErrorsByCorrectLayer()
    {
        // Arrange
        var text = ValidX12.Replace("IEA*1*000000001~", "IEA*1*000000002~");
        var document = EdiDocument.Parse(text);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions()).Validate(document);

        // Assert
        Assert.That(result.ErrorsByLayer.ContainsKey(EdiValidationLayer.Syntactic), Is.True);
        Assert.That(result.ErrorsByLayer[EdiValidationLayer.Syntactic].Any(e => e.Code == "X12-ISA-004"), Is.True);
    }

    [Test]
    public void TestValidate_WhenMaxErrorsIsOne_TruncatesErrorList()
    {
        // Arrange
        var text = ValidX12
            .Replace("IEA*1*000000001~", "IEA*1*000000002~")
            .Replace("GE*1*1~", "GE*2*1~")
            .Replace("SE*4*0001~", "SE*5*0001~");
        var document = EdiDocument.Parse(text);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions { MaxErrors = 1 }).Validate(document);

        // Assert
        Assert.That(result.Errors.Count, Is.EqualTo(1));
    }

    [Test]
    public void TestValidate_WhenLayersFilterIsStructuralOnly_ExcludesSyntacticErrors()
    {
        // Arrange
        var text = ValidX12.Replace("IEA*1*000000001~", "IEA*1*000000002~");
        var document = EdiDocument.Parse(text);

        // Act
        var result = EdiValidator.Create(new EdiValidatorOptions
        {
            Layers = EdiValidationLayer.Structural
        }).Validate(document);

        // Assert
        Assert.That(result.Errors.Any(e => e.Code == "X12-ISA-004"), Is.False);
        Assert.That(result.ErrorsByLayer.ContainsKey(EdiValidationLayer.Syntactic), Is.False);
    }

    [Test]
    public void TestValidateExtension_WhenUsingDefaultOptions_ReturnsValidResult()
    {
        // Arrange
        var document = EdiDocument.Parse(ValidX12);

        // Act
        var result = document.Validate();

        // Assert
        Assert.That(result.IsValid, Is.True);
    }

    private static EdiDocument CreateX12WithDtm(string date)
    {
        var text =
            "ISA*00*          *00*          *ZZ*SENDERID       *ZZ*RECEIVERID     *240101*1200*^*00501*000000001*0*P*:~" +
            "GS*PO*SENDER*RECEIVER*20240101*1200*1*X*004010~" +
            "ST*850*0001~" +
            "BEG*00*SA*PO123~" +
            $"DTM*011*{date}*~" +
            "SE*5*0001~" +
            "GE*1*1~" +
            "IEA*1*000000001~";

        return EdiDocument.Parse(text);
    }

    private sealed class TransactionTypeScopedRule : IEdiValidationRule
    {
        public TransactionTypeScopedRule(string transactionType)
        {
            TransactionType = transactionType;
        }

        public string? TransactionType { get; }
        public EdiDialect? Dialect => null;

        public IEnumerable<EdiValidationError> Validate(EdiTransaction transaction, EdiValidationContext context)
        {
            yield return new EdiValidationError(
                EdiValidationLayer.Semantic,
                EdiValidationSeverity.Error,
                "SCOPED-001",
                "Should not be reached for non-matching transaction types",
                new EdiPosition { SegmentIndex = 0 });
        }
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
}
