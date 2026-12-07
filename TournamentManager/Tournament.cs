using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TournamentManager;

public class Tournament : ObservableObject, IEquatable<Tournament>
{
    private string _name = string.Empty;
    private DateOnly _date;
    private int _players;
    private Player? _winner;

    [Browsable(false)]
    public int Id { get; set; }
    [Browsable(false)]
    public string DisplayName => Name;
    [DisplayName("Nazwa")]
    public string Name
    {
        get => _name;
        set
        {
            if (SetProperty(ref _name, value))
                OnPropertyChanged(nameof(DisplayName));
        }
    }
    [DisplayName("Data")]
    public DateOnly Date
    {
        get => _date;
        set => SetProperty(ref _date, value);
    }
    [DisplayName("Liczba graczy")]
    [ReadOnly(true)]
    public int Players => _players;
    [DisplayName("Zwycięzca")]
    public Player? Winner
    {
        get => _winner;
        set => SetProperty(ref _winner, value);
    }

    public Tournament(int id, string name, DateOnly date, int players, Player? winner)
    {
        Id = id;
        Name = name;
        Date = date;
        _players = players;
        Winner = winner;
    }
    public Tournament() { }

    public void SetPlayersCount(int players)
    {
        SetProperty(ref _players, players, nameof(Players));
    }

    public bool Equals(Tournament? other)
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
        return obj is Tournament other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Id == 0 ? base.GetHashCode() : HashCode.Combine(typeof(Tournament), Id);
    }
}