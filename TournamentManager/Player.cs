using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TournamentManager
{
    public class Player : ObservableObject, IEquatable<Player>
    {
        private string _name = string.Empty;
        private string _lastName = string.Empty;
        private DateOnly _birthDate;

        [Browsable(false)]
        public uint Id { get; set; }
        [Browsable(false)]
        public string DisplayName => $"{Name} {LastName}".Trim();
        [DisplayName("Imię")]
        public string Name
        {
            get => _name;
            set
            {
                if (SetProperty(ref _name, value))
                    OnPropertyChanged(nameof(DisplayName));
            }
        }
        [DisplayName("Nazwisko")]
        public string LastName
        {
            get => _lastName;
            set
            {
                if (SetProperty(ref _lastName, value))
                    OnPropertyChanged(nameof(DisplayName));
            }
        }
        [DisplayName("Data urodzenia")]
        public DateOnly BirthDate
        {
            get => _birthDate;
            set => SetProperty(ref _birthDate, value);
        }
        [DisplayName("Liczba meczów")]
        public int Matches { get; }
        [DisplayName("Liczba wygranych")]
        public int Wins { get;  }
        [DisplayName("Liczba przegranych")]
        public int Losses { get; }
        [DisplayName("Punkty")]
        public int Points { get; }
        public Player(uint id, string name, string lastName, DateOnly birthDate, int matches, int wins, int losses, int points)
        {
            this.Id = id;
            this.Name = name;
            this.LastName = lastName;
            this.BirthDate = birthDate;
            this.Matches = matches;
            this.Wins = wins;
            this.Losses = losses;
            this.Points = points;
        }

        public Player()
        {
        }

        public bool Equals(Player? other)
        {
            if (ReferenceEquals(this, other))
            {
                return true;
            }

            if (other is null)
            {
                return false;
            }
            return Id != 0 && other.Id != 0 && Id == other.Id;
        }

        public override bool Equals(object? obj)
        {
            return obj is Player other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Id == 0 ? base.GetHashCode() : HashCode.Combine(typeof(Player), Id);
        }
    }
}
