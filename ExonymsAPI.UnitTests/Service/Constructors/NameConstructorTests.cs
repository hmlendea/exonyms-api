using System.Collections.Generic;

using NUnit.Framework;

using ExonymsAPI.Service.Processors;

namespace ExonymsAPI.UnitTests.Service.Constructors
{
    public sealed class GermanMiddleHighConstructorTests
    {
        private NameConstructor constructor;

        [SetUp]
        public void SetUp()
        {
            this.constructor = new NameConstructor();
        }

        [Test]
        [TestCase("Aalburg", "Alburc")]
        [TestCase("Aarschot", "Arsot")]
        [TestCase("Ackerhaus", "Akerhous")]
        [TestCase("Agrigent", "Agricent")]
        [TestCase("Ahrensberg", "Ahrenesbërc")]
        [TestCase("Ahrensburg", "Ahrenesburc")]
        [TestCase("Alitten", "Aliten")]
        [TestCase("Alkmaar", "Alkmar")]
        [TestCase("Alnwick", "Alnweich")]
        [TestCase("Alsfeld", "Alsfelt")]
        [TestCase("Altenberg", "Alternbërc")]
        [TestCase("Aschaffenburg", "Asafernburc")]
        [TestCase("Augsburg", "Augsburc")]
        [TestCase("Baden-Württemberg", "Badun-Würtembërc")]
        [TestCase("Balingen", "Balincen")]
        [TestCase("Battenberg", "Baternbërc")]
        [TestCase("Bayern", "Beiren")]
        [TestCase("Bechingen", "Bechincen")]
        [TestCase("Beichlingen", "Beichelincen")]
        [TestCase("Bergschlägen", "Bërcsläcen")]
        [TestCase("Bitburg", "Bitburc")]
        [TestCase("Blankenberg", "Blankernbërc")]
        [TestCase("Böblingen", "Böblincen")]
        [TestCase("Bökelnburg", "Bökelnburc")]
        [TestCase("Bonnhard", "Bunnhard")]
        [TestCase("Bräunlingen", "Bräunlincen")]
        [TestCase("Braunschweig-Lüneburg", "Brauneswích-Lüneburc")]
        [TestCase("Braunschweig", "Brauneswích")]
        [TestCase("Brauweiler", "Brouwílære")]
        [TestCase("Breisgau", "Breisachgöu")]
        [TestCase("Brixen", "Briccen")]
        [TestCase("Brokburg", "Bruchburc")]
        [TestCase("Bromberg", "Brombërc")]
        [TestCase("Bronckhorst", "Brunkhorst")]
        [TestCase("Brunasberg", "Braunesbërc")]
        [TestCase("Brüssel", "Brüzel")]
        [TestCase("Buchenland", "Buchenlant")]
        [TestCase("Buckenham", "Bökenheim")]
        [TestCase("Buckingham", "Bökingheim")]
        [TestCase("Burghausen", "Burchousen")]
        [TestCase("Burgund", "Burcund")]
        [TestCase("Burscheid", "Burseid")]
        [TestCase("Busiasch", "Busias")]
        [TestCase("Christburg", "Christburc")]
        [TestCase("Cloppenburg", "Cloppernburc")]
        [TestCase("Coburg", "Coburc")]
        [TestCase("Comburg", "Comburc")]
        [TestCase("Dagsburg", "Dagsburc")]
        [TestCase("Dannenberg", "Dannernbërc")]
        [TestCase("Darmstadt", "Darmstat")]
        [TestCase("Deutschland", "Deutslant")]
        [TestCase("Dieburg", "Diburc")]
        [TestCase("Diepenau", "Diepenöu")]
        [TestCase("Donnermund", "Thunnermund")]
        [TestCase("Dordrecht", "Thurchtrad")]
        [TestCase("Dörnberg", "Dörnbërc")]
        [TestCase("Dünaburg", "Dünaburc")]
        [TestCase("Ebersberg", "Eberesbërc")]
        [TestCase("Egerberg", "Ecerbërc")]
        [TestCase("Eidsborg", "Eidesborg")]
        [TestCase("Eilenburg", "Eilernburc")]
        [TestCase("Elburg", "Elburc")]
        [TestCase("Ellenbogen", "Ellernbocen")]
        [TestCase("Enschede", "Aniseide")]
        [TestCase("Essen", "Esnede")]
        [TestCase("Esslingen", "Ezlincen")]
        [TestCase("Ettelbruck", "Etelbrök")]
        [TestCase("Falkenberg", "Falkernbërc")]
        [TestCase("Farnsburg", "Farnesburc")]
        [TestCase("Finstingen", "Finestincen")]
        [TestCase("Flandern", "Flantern")]
        [TestCase("Fredriksten", "Fridrichstein")]
        [TestCase("Friesland", "Frislant")]
        [TestCase("Gallenberg", "Challernbërc")]
        [TestCase("Gallien", "Challin")]
        [TestCase("Gardelegen", "Chardelecen")]
        [TestCase("Gauchesholm", "Chouchesholm")]
        [TestCase("Gegensberg", "Checenesbërc")]
        [TestCase("Geislingen", "Cheislincen")]
        [TestCase("Geißeshaupt", "Cheizeshoupt")]
        [TestCase("Genf", "Chenf")]
        [TestCase("Gengeß", "Chengez")]
        [TestCase("Georgenburg", "Cheorcernburc")]
        [TestCase("Georgenthal", "Cheorcental")]
        [TestCase("Geraardsbergen", "Chærerdesbërcen")]
        [TestCase("Gilgenburg", "Chilcernburc")]
        [TestCase("Gleiberg", "Chleibërc")]
        [TestCase("Glenhausen", "Chlenhousen")]
        [TestCase("Glogau", "Chlogöu")]
        [TestCase("Goldingen", "Choldincen")]
        [TestCase("Göteborg", "Chöteborg")]
        [TestCase("Götzenburg", "Chötzernburc")]
        [TestCase("Grantabrücke", "Chrantabruke")]
        [TestCase("Gudensberg", "Chudunesbërc")]
        [TestCase("Güldenfurt", "Chüldunfurt")]
        [TestCase("Hachberg", "Hachbërc")]
        [TestCase("Hagenau", "Hacenöu")]
        [TestCase("Halland", "Hallant")]
        [TestCase("Hallsberg", "Hallebërc")]
        [TestCase("Halsingor", "Halsingar")]
        [TestCase("Hamburg", "Hamburc")]
        [TestCase("Hanau", "Hanöu")]
        [TestCase("Hannover", "Hanovere")]
        [TestCase("Hardenburg", "Hardunburc")]
        [TestCase("Hausweich", "Houswích")]
        [TestCase("Hedal", "Heital")]
        [TestCase("Hedmark", "Heidemark")]
        [TestCase("Heideck", "Heidek")]
        [TestCase("Heidelberg", "Heidelbërc")]
        [TestCase("Hengistburg", "Hengistburc")]
        [TestCase("Hennegau", "Hennegöu")]
        [TestCase("Hereford", "Heerfurt")]
        [TestCase("Hermannsburg", "Hermannesburc")]
        [TestCase("Herrevad", "Hehrewat")]
        [TestCase("Hersfeld", "Heresfelt")]
        [TestCase("Hertford", "Hirsfurt")]
        [TestCase("Hirschberg", "Hiresbërc")]
        [TestCase("Hohenburg", "Hohernburc")]
        [TestCase("Hückeswagen", "Hükeswacen")]
        [TestCase("Hussburg", "Huzburc")]
        [TestCase("Innsbruck", "Innesbrök")]
        [TestCase("Jakobstadt", "Jakobstat")]
        [TestCase("Kanterberg", "Kanterbërc")]
        [TestCase("Kesselberg", "Kezelbërc")]
        [TestCase("Klausenburg", "Klousernburc")]
        [TestCase("Klingenberg", "Klincernbërc")]
        [TestCase("Kokelburg", "Kokelburc")]
        [TestCase("Königsberg", "Königsbërc")]
        [TestCase("Kreutzburg", "Kriutzburc")]
        [TestCase("Kreuzburg", "Kriuzburc")]
        [TestCase("Kreuznach", "Kriuzenach")]
        [TestCase("Kronstadt", "Krunestat")]
        [TestCase("Kuttenberg", "Kuternbërc")]
        [TestCase("Ladenburg", "Ladunburc")]
        [TestCase("Langenau", "Lancenöu")]
        [TestCase("Lauenburg", "Louernburc")]
        [TestCase("Lauenstein", "Louwenestein")]
        [TestCase("Leuchtenberg", "Liuchternbërc")]
        [TestCase("Lundenburg", "Lundunburc")]
        [TestCase("Lüneburg", "Lüneburc")]
        [TestCase("Mecklenburg", "Meklernburc")]
        [TestCase("Mühlhausen", "Mühelhousen")]
        [TestCase("Nordsiebenbürgen", "Nortsibernburcen")]
        [TestCase("Offenburg-Regen", "Ofernburc-Recen")]
        [TestCase("Rastenburg", "Rasternburc")]
        [TestCase("Rügenwalde", "Rücenwalde")]
        [TestCase("Salzberg", "Salzbërc")]
        [TestCase("Scharnikau", "Sarniköu")]
        [TestCase("Siebenbürgen", "Sibernburcen")]
        [TestCase("Taubenberg", "Toubernbërc")]
        [TestCase("Teuerstadt", "Teuerestat")]
        [TestCase("Törzburg", "Törzburc")]
        [TestCase("Tschenstochau", "Czenestochöu")]
        [TestCase("Tschernowitz", "Czernowitz")]
        [TestCase("Weißenburg", "Wízernburc")]
        [TestCase("Westfriesland", "Westfrislant")]
        [TestCase("Wiflisburg", "Wiflisburc")]
        [TestCase("Woldenberg", "Woldunbërc")]
        //[TestCase("Breitenau", "Breitenouwe")]
        //[TestCase("Habsburg", "Habichtsbërc")]
        public void GivenAGermanName_WhenConstructingTheMiddleHighGermanName_ThenTheCorrectNameIsReturned(
            string germanName,
            string middleHighGermanName)
            => Assert.That(constructor.Construct(germanName, "gmh"), Is.EqualTo(middleHighGermanName));

        [Test]
        [TestCase("Test", "Test")]
        [TestCase("", "")]
        public void GivenANonGermanName_WhenConstructingWithGmh_ThenNameIsReturnedUnchanged(
            string name,
            string expected)
            => Assert.That(constructor.Construct(name, "gmh"), Is.EqualTo(expected));

        [Test]
        [TestCase("Test", "Test")]
        [TestCase("", "")]
        public void GivenAnyName_WhenConstructingWithUnknownLanguage_ThenNameIsReturnedUnchanged(
            string name,
            string expected)
            => Assert.That(constructor.Construct(name, "unknown"), Is.EqualTo(expected));

        [Test]
        [TestCase("Berg", "Bërc")]
        [TestCase("Burg", "Burc")]
        [TestCase("Brok", "Bruch")]
        [TestCase("Brun", "Braun")]
        [TestCase("Nord", "Nort")]
        [TestCase("Wei", "Wí")]
        [TestCase("anno", "ano")]
        [TestCase("ay", "ei")]
        [TestCase("dal", "tal")]
        [TestCase("den", "dun")]
        [TestCase("dm", "dem")]
        [TestCase("drecht", "chtrad")]
        [TestCase("ds", "des")]
        [TestCase("dt", "t")]
        [TestCase("ed", "eid")]
        [TestCase("et", "eit")]
        [TestCase("enb", "ernb")]
        [TestCase("erar", "ærer")]
        [TestCase("ere", "eer")]
        [TestCase("err", "ehr")]
        [TestCase("ers", "eres")]
        [TestCase("ert", "irs")]
        [TestCase("euch", "iuch")]
        [TestCase("feld", "felt")]
        [TestCase("ff", "f")]
        [TestCase("ford", "furt")]
        [TestCase("gen", "cen")]
        [TestCase("ger", "cer")]
        [TestCase("ham", "heim")]
        [TestCase("ieb", "ib")]
        [TestCase("ien", "in")]
        [TestCase("ies", "is")]
        [TestCase("iern", "iren")]
        [TestCase("land", "lant")]
        [TestCase("ler", "lære")]
        [TestCase("nas", "nes")]
        [TestCase("or", "ar")]
        [TestCase("Öster", "Ost")]
        [TestCase("ouen", "ouwen")]
        [TestCase("reid", "rid")]
        [TestCase("reu", "riu")]
        [TestCase("rik", "rich")]
        [TestCase("row", "rew")]
        [TestCase("run", "raun")]
        [TestCase("sgau", "sachgöu")]
        [TestCase("ssen", "snede")]
        [TestCase("sten", "stein")]
        [TestCase("thal", "tal")]
        [TestCase("Ts", "Cz")]
        [TestCase("tt", "t")]
        [TestCase("uck", "ök")]
        [TestCase("üd", "üed")]
        [TestCase("vad", "wat")]
        [TestCase("ver", "vere")]
        [TestCase("wick", "weich")]
        [TestCase("wik", "weich")]
        [TestCase("wíg", "wích")]
        [TestCase("x", "cc")]
        [TestCase("zn", "zen")]
        [TestCase("lsbërc", "lebërc")]
        [TestCase("Broun", "Braun")]
        public void GivenASinglePattern_WhenApplyingGmhTransformation_ThenPatternIsTransformed(
            string input,
            string expected)
            => Assert.That(constructor.Construct(input, "gmh"), Is.EqualTo(expected));

        [Test]
        [TestCase("achl", "achel")]
        [TestCase("ck", "k")]
        [TestCase("on", "un")]
        [TestCase("ss", "z")]
        [TestCase("ß", "z")]
        public void GivenALaterPattern_WhenApplyingGmhTransformation_ThenPatternIsTransformed(
            string input,
            string expected)
            => Assert.That(constructor.Construct(input, "gmh"), Is.EqualTo(expected));

        [Test]
        [TestCase("Berg", "Bërc")]
        [TestCase("Burg", "Burc")]
        public void GivenASubstitutionPattern_WhenApplyingCustomTransformations_ThenEveryMatchIsReplaced(
            string input,
            string expected)
        {
            Dictionary<string, string> transformations = new()
            {
                { @"([Bb])erg", "$1ërc" },
                { @"([Bb])[uü]rg", "$1urc" }
            };

            Assert.That(constructor.ApplyTransformations(input, transformations), Is.EqualTo(expected));
        }

        [TestCase("")]
        [TestCase("Bucharest")]
        public void GivenNoTransformations_WhenApplyingThem_ThenTheNameIsUnchanged(string input)
            => Assert.That(constructor.ApplyTransformations(input, new Dictionary<string, string>()), Is.EqualTo(input));

        [Test]
        public void GivenRepeatedPatterns_WhenApplyingTransformations_ThenAllOccurrencesAreReplaced()
        {
            Dictionary<string, string> transformations = new()
            {
                { "ff", "f" }
            };

            Assert.That(constructor.ApplyTransformations("Offenffeld", transformations), Is.EqualTo("Ofenfeld"));
        }
    }
}
