using System;
using System.Collections.Generic;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TournamentManager;

public class Match : ObservableObject
{
    private int _round;
    private Tournament? _tournament;
    private Player? _player1;
    private Player? _player2;
    private Player? _winner;

    [Browsable(false)]
    public int Id { get; set; }
    [DisplayName("Runda")]
    public int Round
    {
        get => _round;
        set => SetProperty(ref _round, value);
    }
    [DisplayName("Turniej")]
    public Tournament? Tournament
    {
        get => _tournament;
        set => SetProperty(ref _tournament, value);
    }
    [DisplayName("Gracz 1")]
    public Player? Player1
    {
        get => _player1;
        set
        {
            if (SetProperty(ref _player1, value))
                OnPropertyChanged(nameof(WinnerOptions));
        }
    }
    [DisplayName("Gracz 2")]
    public Player? Player2
    {
        get => _player2;
        set
        {
            if (SetProperty(ref _player2, value))
                OnPropertyChanged(nameof(WinnerOptions));
        }
    }
    [DisplayName("Zwycięzca")]
    public Player? Winner
    {
        get => _winner;
        set => SetProperty(ref _winner, value);
    }

    public IEnumerable<Player> WinnerOptions
    {
        get
        {
            if (Player1 is null && Player2 is null)
            {
                return Array.Empty<Player>();
            }

            if (Player1 is null)
            {
                return Player2 is null ? Array.Empty<Player>() : new[] { Player2 };
            }

            if (Player2 is null)
            {
                return new[] { Player1 };
            }

            return new[] { Player1, Player2 };
        }
    }
    public Match(int id, int round, Tournament tournament, Player player1, Player player2, Player? winner)
    {
        Id = id;
        Round = round;
        Tournament = tournament;
        Player1 = player1;
        Player2 = player2;
        Winner = winner;
    }

    public Match() { }
}