using System;
using System.IO;
using System.Linq;

namespace UkrUtilities
{
    // Списки імен з assets/*.txt і вибір випадкового. Від гри не залежить.
    internal sealed class NameLists
    {
        private readonly Random _random = new(); // свій, щоб не зсувати Game1.random
        private string[] _boys, _girls, _males, _females, _neutral;
        private string _last;

        public static NameLists Load(string dir, Action<string> onMissing)
        {
            string[] Read(string file)
            {
                string[] names = Array.Empty<string>();
                try
                {
                    names = File.ReadAllLines(Path.Combine(dir, file))
                        .Select(line => line.Trim())
                        .Where(line => line.Length > 0 && line[0] != '#')
                        .Distinct()
                        .ToArray();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                if (names.Length == 0)
                    onMissing(file);
                return names;
            }

            var lists = new NameLists
            {
                _boys = Read("children_male.txt"),
                _girls = Read("children_female.txt"),
                _males = Read("animals_male.txt"),
                _females = Read("animals_female.txt"),
                _neutral = Read("animals_neutral.txt")
            };
            if (lists._neutral.Length == 0)
                lists._neutral = lists._males.Concat(lists._females).ToArray();
            return lists;
        }

        // null = вільних імен (або самого списку) нема, хай ім'я дає сама гра
        public string PickChild(bool male) => this.Pick(male ? _boys : _girls, null);

        // male == null — стать невідома
        public string PickAnimal(bool? male, Func<string, bool> isTaken)
        {
            string[] pool = male switch { true => _males, false => _females, null => _neutral };
            return this.Pick(pool, isTaken) ?? this.Pick(_neutral, isTaken);
        }

        // Йдемо списком з випадкового місця до першого вільного імені. Попереднє не повторюємо
        // (здавалося б, що кубик «не спрацював»), хіба що інших вільних нема. null — усе зайнято.
        private string Pick(string[] pool, Func<string, bool> isTaken)
        {
            int start = _random.Next(Math.Max(pool.Length, 1));
            string spare = null;
            for (int i = 0; i < pool.Length; i++)
            {
                string name = pool[(start + i) % pool.Length];
                if (isTaken?.Invoke(name) == true)
                    continue;
                if (name != _last)
                    return _last = name;
                spare = name;
            }
            return spare;
        }
    }
}
