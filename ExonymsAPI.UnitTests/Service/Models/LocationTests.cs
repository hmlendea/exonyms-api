using System.Collections.Generic;

using NUnit.Framework;

using ExonymsAPI.Service.Models;

namespace ExonymsAPI.UnitTests.Service.Models
{
    public sealed class LocationTests
    {
        [Test]
        public void GivenADefaultName_WhenConstructing_ThenTheDefaultNameIsSet()
        {
            Location location = new("Test City");

            Assert.That(location.DefaultName, Is.EqualTo("Test City"));
        }

        [Test]
        public void GivenNoDefaultName_WhenConstructing_ThenTheDefaultNameIsNull()
        {
            Location location = new();

            Assert.That(location.DefaultName, Is.Null);
        }
        [Test]
        public void GivenALocation_WhenConstructing_ThenTheNamesDictionaryIsEmpty()
        {
            Location location = new("Test City");

            Assert.That(location.Names, Is.Empty);
        }

        [Test]
        public void GivenALocation_WhenAddingNames_ThenTheNamesAreStored()
        {
            Location location = new("Test City")
            {
                Names = new Dictionary<string, Name>
                {
                    { "de", new Name("Test Stadt") }
                }
            };

            Assert.That(location.Names, Has.Count.EqualTo(1));
            Assert.That(location.Names["de"].Value, Is.EqualTo("Test Stadt"));
        }
    }
}