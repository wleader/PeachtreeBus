using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.ClassNames;

namespace PeachtreeBus.Abstractions.Tests.ClassNames;

[TestClass]
public class ClassNameJsonConverterFixture 
    : JsonConverterFixture<ClassName, string, ClassName.ClassNameJsonConverter, ClassNameJsonConverterFixture>
        , IEnumerableJsonConvertTestData<ClassName>
{
    public override IEnumerable<JsonConvertTestData<ClassName>> GetTestData()
    {
        yield return FromString("System.String, System.Private.CoreLib");
        yield return FromString("Not a valid class name");
        JsonConvertTestData<ClassName> FromString(string value) => new(new(value), $"\"{value}\"");
    }
}