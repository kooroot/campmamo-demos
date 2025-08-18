use starknet::{ContractAddress};

// ===== Card Types =====
#[derive(Copy, Drop, Serde, Debug, PartialEq, Introspect)]
pub enum Suit {
    Spades,
    Hearts,
    Diamonds,
    Clubs,
}

#[derive(Copy, Drop, Serde, Debug, PartialEq, IntrospectPacked)]
pub struct Card {
    pub suit: Suit,
    pub rank: u8, // 2-14 (2-10, J=11, Q=12, K=13, A=14)
}

// ===== Player State =====
#[derive(Copy, Drop, Serde, Debug)]
#[dojo::model]
pub struct Player {
    #[key]
    pub table_id: u256,
    #[key]
    pub seat: u8,
    pub address: ContractAddress,
    pub chips: u256,
    pub current_bet: u256,
    pub hole_card_commitment: felt252, // Hash of hole cards + nonce
    pub is_active: bool,
    pub is_all_in: bool,
    pub has_folded: bool,
    pub time_bank: u32,
}

// ===== Table State =====
#[derive(Copy, Drop, Serde, Debug)]
#[dojo::model]
pub struct Table {
    #[key]
    pub table_id: u256,
    pub max_players: u8,
    pub small_blind: u256,
    pub big_blind: u256,
    pub min_buy_in: u256,
    pub max_buy_in: u256,
    pub current_players: u8,
    pub game_started: bool,
    pub created_at: u64,
}

// ===== Hand State =====
#[derive(Copy, Drop, Serde, Debug)]
#[dojo::model]
pub struct Hand {
    #[key]
    pub table_id: u256,
    #[key]
    pub hand_number: u64,
    pub deck_seed: felt252,
    pub pot: u256,
    pub current_bet: u256,
    pub min_raise: u256,
    pub dealer_seat: u8,
    pub action_seat: u8,
    pub betting_round: u8, // 0: preflop, 1: flop, 2: turn, 3: river
    pub community_cards_revealed: u8, // Number of community cards revealed
    pub last_aggressor: u8,
    pub players_acted: u8,
    pub hand_complete: bool,
}

// ===== Community Cards =====
#[derive(Copy, Drop, Serde, Debug)]
#[dojo::model]
pub struct CommunityCards {
    #[key]
    pub table_id: u256,
    #[key]
    pub hand_number: u64,
    pub flop1_suit: u8,
    pub flop1_rank: u8,
    pub flop2_suit: u8,
    pub flop2_rank: u8,
    pub flop3_suit: u8,
    pub flop3_rank: u8,
    pub turn_suit: u8,
    pub turn_rank: u8,
    pub river_suit: u8,
    pub river_rank: u8,
}

// ===== Player Statistics =====
#[derive(Copy, Drop, Serde, Debug)]
#[dojo::model]
pub struct PlayerStats {
    #[key]
    pub player: ContractAddress,
    pub total_hands: u64,
    pub hands_won: u64,
    pub total_winnings: u256,
    pub total_losses: u256,
    pub biggest_pot: u256,
    pub tournaments_played: u32,
    pub tournaments_won: u32,
}

// ===== Betting Action =====
#[derive(Copy, Drop, Serde, Debug, PartialEq, Introspect)]
pub enum BettingAction {
    Fold,
    Check,
    Call,
    Bet,
    Raise,
    AllIn,
}

// ===== Hand Ranking =====
#[derive(Copy, Drop, Serde, Debug, PartialEq, Introspect)]
pub enum HandRank {
    HighCard,
    OnePair,
    TwoPair,
    ThreeOfAKind,
    Straight,
    Flush,
    FullHouse,
    FourOfAKind,
    StraightFlush,
    RoyalFlush,
}

// ===== Side Pot for All-In situations =====
#[derive(Copy, Drop, Serde, Debug)]
#[dojo::model]
pub struct SidePot {
    #[key]
    pub table_id: u256,
    #[key]
    pub hand_number: u64,
    #[key]
    pub pot_index: u8,
    pub amount: u256,
    pub eligible_players: u32, // Bitmap of eligible players
}

// ===== Tournament =====
#[derive(Copy, Drop, Serde, Debug)]
#[dojo::model]
pub struct Tournament {
    #[key]
    pub tournament_id: u256,
    pub name: felt252,
    pub buy_in: u256,
    pub starting_chips: u256,
    pub max_players: u32,
    pub registered_players: u32,
    pub status: u8, // 0: registering, 1: running, 2: completed
    pub prize_pool: u256,
    pub start_time: u64,
}

// ===== Player Hole Cards (for reveal) =====
#[derive(Copy, Drop, Serde, Debug)]
#[dojo::model]
pub struct HoleCards {
    #[key]
    pub table_id: u256,
    #[key]
    pub hand_number: u64,
    #[key]
    pub player: ContractAddress,
    pub card1_suit: u8,
    pub card1_rank: u8,
    pub card2_suit: u8,
    pub card2_rank: u8,
    pub nonce: felt252,
    pub revealed: bool,
}