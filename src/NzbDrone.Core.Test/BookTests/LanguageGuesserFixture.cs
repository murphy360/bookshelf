using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books.Calibre;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.BookTests
{
    [TestFixture]
    public class LanguageGuesserFixture : CoreTest
    {
        [TestCase("The Lightning Thief (Percy Jackson and the Olympians, #1)", null, "eng")]
        [TestCase("The Lost Hero", "Jason has a problem. He doesn't remember anything before waking up on a bus full of kids on a field trip. Apparently he has a girlfriend named Piper, and his best friend is a kid named Leo.", "eng")]
        [TestCase("La Battaglia del Labirinto", "Percy non ha nessuna intenzione di passare il primo anno di scuola superiore a combattere i mostri. Ma il labirinto di Dedalo nasconde una minaccia per gli dei e per il campo.", "ita")]
        [TestCase("De bliksemdief", "Percy Jackson is een probleemkind en hij wordt van school gestuurd. Hij ontdekt dat hij de zoon van een god is en dat zijn moeder in gevaar is.", "nld")]
        [TestCase("El ladrón del rayo", "Percy Jackson está a punto de ser expulsado del colegio. Su madre lo lleva a la playa, pero allí descubre que los dioses del Olimpo son reales y que él es hijo de uno de ellos.", "spa")]
        [TestCase("Le Voleur de foudre", "Percy Jackson est un adolescent qui a des problèmes. Il apprend qu'il est le fils d'un dieu grec et il part avec ses amis pour retrouver la foudre de Zeus.", "fra")]
        [TestCase("Diebe im Olymp", "Percy Jackson ist ein ganz normaler Junge, bis er erfährt, dass er der Sohn eines griechischen Gottes ist und sich auf eine gefährliche Reise begeben muss.", "deu")]
        [TestCase("O Ladrão de Raios", "Percy Jackson é um garoto com problemas na escola. Ele descobre que é filho de um deus grego e que precisa recuperar o raio de Zeus antes que comece uma guerra.", "por")]
        [TestCase("El lladre del llamp", "En Percy Jackson és un noi amb problemes a l'escola. Descobreix que és fill d'un déu grec i que ha de recuperar el llamp de Zeus amb els seus amics.", "cat")]
        [TestCase("Złodziej pioruna", "Percy Jackson nie jest zwykłym chłopcem. Dowiaduje się, że jest synem greckiego boga i musi odnaleźć piorun, który został skradziony.", "pol")]
        [TestCase("Похититель молний", "Перси Джексон узнает, что он сын бога, и вместе с друзьями отправляется в путешествие, чтобы найти молнию Зевса.", "rus")]
        [TestCase("Περσί Τζάκσον και ο Κλέφτης της Αστραπής", null, "ell")]
        [TestCase("パーシー・ジャクソンとオリンポスの神々", null, "jpn")]
        [TestCase("波西傑克森神火之賊", null, "zho")]
        [TestCase("퍼시 잭슨과 번개 도둑", null, "kor")]
        public void should_guess_language(string title, string description, string expected)
        {
            LanguageGuesser.Guess(title, description).Should().Be(expected);
        }

        [TestCase(null, null)]
        [TestCase("", "")]
        [TestCase("Percy Jackson", null)]
        [TestCase("The Lightning Thief", null)]
        [TestCase("La Battaglia del Labirinto", null)]
        [TestCase("12345", "!!!")]
        public void should_not_guess_from_too_little_text(string title, string description)
        {
            LanguageGuesser.Guess(title, description).Should().BeNull();
        }
    }
}
