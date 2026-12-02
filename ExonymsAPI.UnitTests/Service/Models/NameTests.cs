using NUnit.Framework;

using ExonymsAPI.Service.Models;

namespace ExonymsAPI.UnitTests.Service.Models
{
    public sealed class NameTests
    {
        [Test]
        public void GivenANameWithOnlyAnOriginalValue_WhenReadingTheValue_ThenTheOriginalValueIsReturned()
        {
            Name name = new("OriginalValue");

            Assert.That(name.Value, Is.EqualTo("OriginalValue"));
        }

        [Test]
        public void GivenANameWithAnExplicitValue_WhenReadingTheValue_ThenTheExplicitValueIsReturned()
        {
            Name name = new("OriginalValue") { Value = "ProcessedValue" };

            Assert.That(name.Value, Is.EqualTo("ProcessedValue"));
        }

        [Test]
        public void GivenANameWithANullValue_WhenReadingTheValue_ThenTheOriginalValueIsReturned()
        {
            Name name = new("OriginalValue") { Value = null! };

            Assert.That(name.Value, Is.EqualTo("OriginalValue"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenANameWithABlankValue_WhenReadingTheValue_ThenTheOriginalValueIsReturned(
            string value)
        {
            Name name = new("OriginalValue") { Value = value };

            Assert.That(name.Value, Is.EqualTo("OriginalValue"));
        }

        [Test]
        public void GivenAName_WhenCreated_ThenTheOriginalValueAndCommentAreUnset()
        {
            Name name = new("OriginalValue");

            Assert.That(name.OriginalValue, Is.EqualTo("OriginalValue"));
            Assert.That(name.Comment, Is.Null);
        }

        [Test]
        public void GivenANullName_WhenCheckingIsNullOrWhiteSpace_ThenTrueIsReturned()
            => Assert.That(Name.IsNullOrWhiteSpace(null!), Is.True);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenANameWithABlankValue_WhenCheckingIsNullOrWhiteSpace_ThenTrueIsReturned(
            string value)
        {
            Name name = new(value);

            Assert.That(Name.IsNullOrWhiteSpace(name), Is.True);
        }

        [Test]
        public void GivenANameWithAValue_WhenCheckingIsNullOrWhiteSpace_ThenFalseIsReturned()
        {
            Name name = new("Valid");

            Assert.That(Name.IsNullOrWhiteSpace(name), Is.False);
        }

        [Test]
        public void GivenTwoNamesWithTheSameValue_WhenComparing_ThenTheyAreEqual()
        {
            Name first = new("Value");
            Name second = new("Value") { Value = "Value" };

            Assert.That(first, Is.EqualTo(second));
        }

        [Test]
        public void GivenTwoNamesWithDifferentValues_WhenComparing_ThenTheyAreNotEqual()
        {
            Name first = new("Value");
            Name second = new("OtherValue");

            Assert.That(first, Is.Not.EqualTo(second));
        }

        [Test]
        public void GivenAName_WhenComparingWithNull_ThenTheyAreNotEqual()
        {
            Name name = new("Value");

            Assert.That(name.Equals((Name)null!), Is.False);
        }

        [Test]
        public void GivenTwoNamesWithTheSameValue_WhenGettingHashCodes_ThenTheyMatch()
        {
            Name first = new("Value");
            Name second = new("Value");

            Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
        }

        [Test]
        public void GivenANameWithoutAnyValue_WhenGettingHashCode_ThenZeroIsReturned()
        {
            Name name = new(null!);

            Assert.That(name.GetHashCode(), Is.EqualTo(0));
        }

        [Test]
        public void GivenAName_WhenComparingWithAnObject_ThenTheValueEqualityIsUsed()
        {
            Name name = new("Value");
            object sameValue = new Name("Value");

            Assert.That(name.Equals(sameValue), Is.True);
        }

        [Test]
        public void GivenAName_WhenComparingWithAnUnrelatedObject_ThenTheyAreNotEqual()
        {
            Name name = new("Value");

            Assert.That(name.Equals("Value"), Is.False);
        }
    }
}