use texas_holdem::models::*;
use starknet::{ContractAddress};

// Interface for Texas Hold'em game actions
#[starknet::interface]
pub trait IPokerActions<T> {
    // Table management
    fn create_table(
        ref self: T,
        max_players: u8,
        small_blind: u256,
        big_blind: u256,
        min_buy_in: u256,
        max_buy_in: u256
    ) -> u256;
    
    fn join_table(ref self: T, table_id: u256, seat: u8, buy_in: u256);
    fn leave_table(ref self: T, table_id: u256);
    fn add_chips(ref self: T, table_id: u256, amount: u256);
    
    // Game flow
    fn start_hand(ref self: T, table_id: u256);
    fn commit_hole_cards(ref self: T, table_id: u256, commitment: felt252);
    fn reveal_hole_cards(
        ref self: T,
        table_id: u256,
        card1_suit: u8,
        card1_rank: u8,
        card2_suit: u8,
        card2_rank: u8,
        nonce: felt252
    );
    
    // Betting actions
    fn fold(ref self: T, table_id: u256);
    fn check(ref self: T, table_id: u256);
    fn call(ref self: T, table_id: u256);
    fn bet(ref self: T, table_id: u256, amount: u256);
    fn raise_bet(ref self: T, table_id: u256, amount: u256);
    fn all_in(ref self: T, table_id: u256);
    
    // Round progression
    fn reveal_flop(ref self: T, table_id: u256);
    fn reveal_turn(ref self: T, table_id: u256);
    fn reveal_river(ref self: T, table_id: u256);
    fn showdown(ref self: T, table_id: u256);
}

#[dojo::contract]
pub mod poker_actions {
    use super::IPokerActions;
    use texas_holdem::models::{
        Player, Table, Hand, CommunityCards, PlayerStats, HoleCards, SidePot,
        BettingAction, HandRank, Card, Suit
    };
    use starknet::{ContractAddress, get_caller_address, get_block_timestamp};
    use core::pedersen::pedersen;
    use dojo::model::{ModelStorage};
    use dojo::event::{EventStorage};

    // Events
    #[derive(Copy, Drop, Serde)]
    #[dojo::event]
    pub struct TableCreated {
        #[key]
        pub table_id: u256,
        pub creator: ContractAddress,
        pub small_blind: u256,
        pub big_blind: u256,
    }
    
    #[derive(Copy, Drop, Serde)]
    #[dojo::event]
    pub struct PlayerJoined {
        #[key]
        pub table_id: u256,
        pub player: ContractAddress,
        pub seat: u8,
        pub chips: u256,
    }
    
    #[derive(Copy, Drop, Serde)]
    #[dojo::event]
    pub struct HandStarted {
        #[key]
        pub table_id: u256,
        pub hand_number: u64,
        pub dealer_seat: u8,
    }
    
    #[derive(Copy, Drop, Serde)]
    #[dojo::event]
    pub struct PlayerAction {
        #[key]
        pub table_id: u256,
        pub player: ContractAddress,
        pub action: felt252,
        pub amount: u256,
    }
    
    #[derive(Copy, Drop, Serde)]
    #[dojo::event]
    pub struct PotWon {
        #[key]
        pub table_id: u256,
        pub winner: ContractAddress,
        pub amount: u256,
    }

    #[abi(embed_v0)]
    impl PokerActionsImpl of IPokerActions<ContractState> {
        fn create_table(
            ref self: ContractState,
            max_players: u8,
            small_blind: u256,
            big_blind: u256,
            min_buy_in: u256,
            max_buy_in: u256
        ) -> u256 {
            let mut world = self.world_default();
            let creator = get_caller_address();
            let table_id = pedersen(creator.into(), get_block_timestamp().into()).into();
            
            // Validate parameters
            assert(max_players >= 2 && max_players <= 9, 'Invalid max players');
            assert(small_blind > 0 && big_blind == small_blind * 2, 'Invalid blinds');
            assert(min_buy_in >= big_blind * 20, 'Min buy-in too low');
            assert(max_buy_in >= min_buy_in, 'Invalid buy-in range');
            
            let table = Table {
                table_id,
                max_players,
                small_blind,
                big_blind,
                min_buy_in,
                max_buy_in,
                current_players: 0,
                game_started: false,
                created_at: get_block_timestamp(),
            };
            
            world.write_model(@table);
            world.emit_event(@TableCreated {
                table_id,
                creator,
                small_blind,
                big_blind,
            });
            
            table_id
        }
        
        fn join_table(ref self: ContractState, table_id: u256, seat: u8, buy_in: u256) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Get table
            let mut table: Table = world.read_model((table_id,));
            assert(table.table_id == table_id, 'Table does not exist');
            assert(seat < table.max_players, 'Invalid seat');
            assert(buy_in >= table.min_buy_in && buy_in <= table.max_buy_in, 'Invalid buy-in');
            
            // Check if seat is empty
            let existing_player: Player = world.read_model((table_id, seat));
            let zero_address: ContractAddress = 0.try_into().unwrap();
            assert(existing_player.address == zero_address || !existing_player.is_active, 'Seat occupied');
            
            // Create player
            let player = Player {
                table_id,
                seat,
                address: player_address,
                chips: buy_in,
                current_bet: 0,
                hole_card_commitment: 0,
                is_active: true,
                is_all_in: false,
                has_folded: false,
                time_bank: 30,
            };
            
            world.write_model(@player);
            
            // Update table
            table.current_players += 1;
            world.write_model(@table);
            
            world.emit_event(@PlayerJoined {
                table_id,
                player: player_address,
                seat,
                chips: buy_in,
            });
        }
        
        fn leave_table(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Find player's seat
            let mut seat = 0_u8;
            let mut found = false;
            let table: Table = world.read_model((table_id,));
            
            loop {
                if seat >= table.max_players {
                    break;
                }
                
                let player: Player = world.read_model((table_id, seat));
                if player.address == player_address {
                    found = true;
                    break;
                }
                seat += 1;
            };
            
            assert(found, 'Player not at table');
            
            // Get current hand
            let hand: Hand = world.read_model((table_id, 0)); // Latest hand
            assert(!hand.hand_complete || hand.hand_number == 0, 'Cannot leave during hand');
            
            // Remove player
            let mut player: Player = world.read_model((table_id, seat));
            player.is_active = false;
            world.write_model(@player);
            
            // Update table
            let mut table: Table = world.read_model((table_id,));
            table.current_players -= 1;
            world.write_model(@table);
        }
        
        fn add_chips(ref self: ContractState, table_id: u256, amount: u256) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Find player
            let mut seat = 0_u8;
            let mut found = false;
            let table: Table = world.read_model((table_id,));
            
            loop {
                if seat >= table.max_players {
                    break;
                }
                
                let player: Player = world.read_model((table_id, seat));
                if player.address == player_address {
                    found = true;
                    break;
                }
                seat += 1;
            };
            
            assert(found, 'Player not at table');
            
            // Add chips
            let mut player: Player = world.read_model((table_id, seat));
            player.chips += amount;
            assert(player.chips <= table.max_buy_in, 'Exceeds max buy-in');
            world.write_model(@player);
        }
        
        fn start_hand(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            
            // Get table
            let mut table: Table = world.read_model((table_id,));
            assert(table.current_players >= 2, 'Not enough players');
            assert(!table.game_started, 'Game already started');
            
            // Get previous hand number
            let prev_hand: Hand = world.read_model((table_id, 0));
            let hand_number = if prev_hand.table_id == table_id { prev_hand.hand_number + 1 } else { 1 };
            
            // Generate deck seed (should use VRF in production)
            let deck_seed = pedersen(table_id.low.into(), get_block_timestamp().into());
            
            // Find dealer position
            let dealer_seat = if hand_number == 1 { 0 } else { (prev_hand.dealer_seat + 1) % table.max_players };
            
            // Create new hand
            let hand = Hand {
                table_id,
                hand_number,
                deck_seed,
                pot: 0,
                current_bet: table.big_blind,
                min_raise: table.big_blind,
                dealer_seat,
                action_seat: (dealer_seat + 3) % table.max_players, // UTG
                betting_round: 0, // preflop
                community_cards_revealed: 0,
                last_aggressor: dealer_seat,
                players_acted: 0,
                hand_complete: false,
            };
            
            world.write_model(@hand);
            
            // Post blinds
            self.post_blinds(table_id, hand_number, dealer_seat, table.small_blind, table.big_blind);
            
            table.game_started = true;
            world.write_model(@table);
            
            world.emit_event(@HandStarted {
                table_id,
                hand_number,
                dealer_seat,
            });
        }
        
        fn commit_hole_cards(ref self: ContractState, table_id: u256, commitment: felt252) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Find player
            let seat = self.find_player_seat(table_id, player_address);
            let mut player: Player = world.read_model((table_id, seat));
            
            // Store commitment
            player.hole_card_commitment = commitment;
            world.write_model(@player);
        }
        
        fn reveal_hole_cards(
            ref self: ContractState,
            table_id: u256,
            card1_suit: u8,
            card1_rank: u8,
            card2_suit: u8,
            card2_rank: u8,
            nonce: felt252
        ) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Get current hand
            let hand: Hand = world.read_model((table_id, 0));
            
            // Find player
            let seat = self.find_player_seat(table_id, player_address);
            let player: Player = world.read_model((table_id, seat));
            
            // Verify commitment
            let computed_commitment = self.compute_card_commitment(
                card1_suit, card1_rank, card2_suit, card2_rank, nonce
            );
            assert(computed_commitment == player.hole_card_commitment, 'Invalid reveal');
            
            // Store revealed cards
            let hole_cards = HoleCards {
                table_id,
                hand_number: hand.hand_number,
                player: player_address,
                card1_suit,
                card1_rank,
                card2_suit,
                card2_rank,
                nonce,
                revealed: true,
            };
            
            world.write_model(@hole_cards);
        }
        
        fn fold(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Find player
            let seat = self.find_player_seat(table_id, player_address);
            let mut player: Player = world.read_model((table_id, seat));
            
            // Validate action
            let hand: Hand = world.read_model((table_id, 0));
            assert(!hand.hand_complete, 'Hand is complete');
            assert(hand.action_seat == seat, 'Not your turn');
            assert(!player.has_folded, 'Already folded');
            
            // Fold
            player.has_folded = true;
            world.write_model(@player);
            
            // Move to next player
            self.advance_action(table_id);
            
            world.emit_event(@PlayerAction {
                table_id,
                player: player_address,
                action: 'fold',
                amount: 0,
            });
        }
        
        fn check(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Find player
            let seat = self.find_player_seat(table_id, player_address);
            let player: Player = world.read_model((table_id, seat));
            
            // Validate action
            let hand: Hand = world.read_model((table_id, 0));
            assert(!hand.hand_complete, 'Hand is complete');
            assert(hand.action_seat == seat, 'Not your turn');
            assert(player.current_bet == hand.current_bet, 'Cannot check');
            
            // Move to next player
            self.advance_action(table_id);
            
            world.emit_event(@PlayerAction {
                table_id,
                player: player_address,
                action: 'check',
                amount: 0,
            });
        }
        
        fn call(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Find player
            let seat = self.find_player_seat(table_id, player_address);
            let mut player: Player = world.read_model((table_id, seat));
            
            // Validate action
            let mut hand: Hand = world.read_model((table_id, 0));
            assert(!hand.hand_complete, 'Hand is complete');
            assert(hand.action_seat == seat, 'Not your turn');
            
            // Calculate call amount
            let call_amount = hand.current_bet - player.current_bet;
            assert(call_amount > 0, 'Nothing to call');
            
            // Handle all-in
            let actual_amount = if call_amount >= player.chips {
                player.chips
            } else {
                call_amount
            };
            
            // Update player
            player.chips -= actual_amount;
            player.current_bet += actual_amount;
            if player.chips == 0 {
                player.is_all_in = true;
            }
            world.write_model(@player);
            
            // Update pot
            hand.pot += actual_amount;
            world.write_model(@hand);
            
            // Move to next player
            self.advance_action(table_id);
            
            world.emit_event(@PlayerAction {
                table_id,
                player: player_address,
                action: 'call',
                amount: actual_amount,
            });
        }
        
        fn bet(ref self: ContractState, table_id: u256, amount: u256) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Find player
            let seat = self.find_player_seat(table_id, player_address);
            let mut player: Player = world.read_model((table_id, seat));
            
            // Validate action
            let mut hand: Hand = world.read_model((table_id, 0));
            assert(!hand.hand_complete, 'Hand is complete');
            assert(hand.action_seat == seat, 'Not your turn');
            assert(hand.current_bet == 0, 'Cannot bet, must raise');
            assert(amount >= hand.min_raise, 'Bet too small');
            assert(amount <= player.chips, 'Insufficient chips');
            
            // Update player
            player.chips -= amount;
            player.current_bet = amount;
            if player.chips == 0 {
                player.is_all_in = true;
            }
            world.write_model(@player);
            
            // Update hand
            hand.pot += amount;
            hand.current_bet = amount;
            hand.min_raise = amount;
            hand.last_aggressor = seat;
            world.write_model(@hand);
            
            // Move to next player
            self.advance_action(table_id);
            
            world.emit_event(@PlayerAction {
                table_id,
                player: player_address,
                action: 'bet',
                amount,
            });
        }
        
        fn raise_bet(ref self: ContractState, table_id: u256, amount: u256) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Find player
            let seat = self.find_player_seat(table_id, player_address);
            let mut player: Player = world.read_model((table_id, seat));
            
            // Validate action
            let mut hand: Hand = world.read_model((table_id, 0));
            assert(!hand.hand_complete, 'Hand is complete');
            assert(hand.action_seat == seat, 'Not your turn');
            assert(hand.current_bet > 0, 'Nothing to raise');
            assert(amount >= hand.min_raise, 'Raise too small');
            
            // Calculate total amount needed
            let total_amount = hand.current_bet + amount - player.current_bet;
            assert(total_amount <= player.chips, 'Insufficient chips');
            
            // Update player
            player.chips -= total_amount;
            player.current_bet = hand.current_bet + amount;
            if player.chips == 0 {
                player.is_all_in = true;
            }
            world.write_model(@player);
            
            // Update hand
            hand.pot += total_amount;
            hand.current_bet = player.current_bet;
            hand.min_raise = amount;
            hand.last_aggressor = seat;
            world.write_model(@hand);
            
            // Move to next player
            self.advance_action(table_id);
            
            world.emit_event(@PlayerAction {
                table_id,
                player: player_address,
                action: 'raise',
                amount: total_amount,
            });
        }
        
        fn all_in(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            let player_address = get_caller_address();
            
            // Find player
            let seat = self.find_player_seat(table_id, player_address);
            let mut player: Player = world.read_model((table_id, seat));
            
            // Validate action
            let mut hand: Hand = world.read_model((table_id, 0));
            assert(!hand.hand_complete, 'Hand is complete');
            assert(hand.action_seat == seat, 'Not your turn');
            assert(player.chips > 0, 'No chips to go all-in');
            
            // Go all-in
            let all_in_amount = player.chips;
            player.chips = 0;
            player.current_bet += all_in_amount;
            player.is_all_in = true;
            world.write_model(@player);
            
            // Update hand
            hand.pot += all_in_amount;
            if player.current_bet > hand.current_bet {
                hand.current_bet = player.current_bet;
                hand.last_aggressor = seat;
            }
            world.write_model(@hand);
            
            // Move to next player
            self.advance_action(table_id);
            
            world.emit_event(@PlayerAction {
                table_id,
                player: player_address,
                action: 'all_in',
                amount: all_in_amount,
            });
        }
        
        fn reveal_flop(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            
            // Get hand
            let mut hand: Hand = world.read_model((table_id, 0));
            assert(hand.betting_round == 1, 'Not flop round');
            assert(hand.community_cards_revealed == 0, 'Flop already revealed');
            
            // Generate flop cards (should use proper randomness)
            let seed = pedersen(hand.deck_seed, 'flop');
            
            let community_cards = CommunityCards {
                table_id,
                hand_number: hand.hand_number,
                flop1_suit: 0, // Simplified for now
                flop1_rank: 2,
                flop2_suit: 1,
                flop2_rank: 3,
                flop3_suit: 2,
                flop3_rank: 4,
                turn_suit: 0,
                turn_rank: 0,
                river_suit: 0,
                river_rank: 0,
            };
            
            world.write_model(@community_cards);
            
            hand.community_cards_revealed = 3;
            world.write_model(@hand);
        }
        
        fn reveal_turn(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            
            // Get hand
            let mut hand: Hand = world.read_model((table_id, 0));
            assert(hand.betting_round == 2, 'Not turn round');
            assert(hand.community_cards_revealed == 3, 'Flop not revealed');
            
            // Generate turn card
            let seed = pedersen(hand.deck_seed, 'turn');
            
            let mut community_cards: CommunityCards = world.read_model((table_id, hand.hand_number));
            community_cards.turn_suit = 3; // Simplified for now
            community_cards.turn_rank = 5;
            
            world.write_model(@community_cards);
            
            hand.community_cards_revealed = 4;
            world.write_model(@hand);
        }
        
        fn reveal_river(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            
            // Get hand
            let mut hand: Hand = world.read_model((table_id, 0));
            assert(hand.betting_round == 3, 'Not river round');
            assert(hand.community_cards_revealed == 4, 'Turn not revealed');
            
            // Generate river card
            let seed = pedersen(hand.deck_seed, 'river');
            
            let mut community_cards: CommunityCards = world.read_model((table_id, hand.hand_number));
            community_cards.river_suit = 0; // Simplified for now
            community_cards.river_rank = 6;
            
            world.write_model(@community_cards);
            
            hand.community_cards_revealed = 5;
            world.write_model(@hand);
        }
        
        fn showdown(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            
            // Get hand
            let mut hand: Hand = world.read_model((table_id, 0));
            assert(hand.betting_round == 3, 'Not at showdown');
            assert(!hand.hand_complete, 'Hand already complete');
            
            // TODO: Evaluate hands and determine winner
            // This requires implementing hand evaluation logic
            
            // Mark hand as complete
            hand.hand_complete = true;
            world.write_model(@hand);
            
            // Reset for next hand
            let mut table: Table = world.read_model((table_id,));
            table.game_started = false;
            world.write_model(@table);
        }
    }
    
    // Internal functions
    #[generate_trait]
    impl InternalImpl of InternalTrait {
        fn world_default(self: @ContractState) -> dojo::world::WorldStorage {
            self.world(@"texas_holdem")
        }
        
        fn find_player_seat(
            self: @ContractState,
            table_id: u256,
            player_address: ContractAddress
        ) -> u8 {
            let world = self.world_default();
            let table: Table = world.read_model((table_id,));
            let mut seat = 0_u8;
            let mut found_seat = 0_u8;
            let mut found = false;
            
            loop {
                if seat >= table.max_players {
                    break;
                }
                
                let player: Player = world.read_model((table_id, seat));
                if player.address == player_address {
                    found_seat = seat;
                    found = true;
                    break;
                }
                seat += 1;
            };
            
            assert(found, 'Player not found at table');
            found_seat
        }
        
        fn compute_card_commitment(
            self: @ContractState,
            card1_suit: u8,
            card1_rank: u8,
            card2_suit: u8,
            card2_rank: u8,
            nonce: felt252
        ) -> felt252 {
            let card1_data: felt252 = (card1_suit.into() * 256 + card1_rank.into()).into();
            let card2_data: felt252 = (card2_suit.into() * 256 + card2_rank.into()).into();
            pedersen(pedersen(card1_data, card2_data), nonce)
        }
        
        fn post_blinds(
            ref self: ContractState,
            table_id: u256,
            hand_number: u64,
            dealer_seat: u8,
            small_blind: u256,
            big_blind: u256
        ) {
            let mut world = self.world_default();
            let table: Table = world.read_model((table_id,));
            
            // Find small blind seat
            let mut sb_seat = (dealer_seat + 1) % table.max_players;
            let mut bb_seat = (dealer_seat + 2) % table.max_players;
            
            // Post small blind
            let mut sb_player: Player = world.read_model((table_id, sb_seat));
            if sb_player.is_active && !sb_player.has_folded {
                let sb_amount = if sb_player.chips < small_blind { sb_player.chips } else { small_blind };
                sb_player.chips -= sb_amount;
                sb_player.current_bet = sb_amount;
                if sb_player.chips == 0 {
                    sb_player.is_all_in = true;
                }
                world.write_model(@sb_player);
                
                let mut hand: Hand = world.read_model((table_id, 0));
                hand.pot += sb_amount;
                world.write_model(@hand);
            }
            
            // Post big blind
            let mut bb_player: Player = world.read_model((table_id, bb_seat));
            if bb_player.is_active && !bb_player.has_folded {
                let bb_amount = if bb_player.chips < big_blind { bb_player.chips } else { big_blind };
                bb_player.chips -= bb_amount;
                bb_player.current_bet = bb_amount;
                if bb_player.chips == 0 {
                    bb_player.is_all_in = true;
                }
                world.write_model(@bb_player);
                
                let mut hand: Hand = world.read_model((table_id, 0));
                hand.pot += bb_amount;
                world.write_model(@hand);
            }
        }
        
        fn advance_action(ref self: ContractState, table_id: u256) {
            let mut world = self.world_default();
            let mut hand: Hand = world.read_model((table_id, 0));
            let table: Table = world.read_model((table_id,));
            
            // Find next active player
            let mut next_seat = (hand.action_seat + 1) % table.max_players;
            let mut found = false;
            let mut checked_all = false;
            
            loop {
                if next_seat == hand.action_seat {
                    checked_all = true;
                    break;
                }
                
                let player: Player = world.read_model((table_id, next_seat));
                if player.is_active && !player.has_folded && !player.is_all_in {
                    found = true;
                    break;
                }
                
                next_seat = (next_seat + 1) % table.max_players;
            };
            
            if found {
                hand.action_seat = next_seat;
                hand.players_acted += 1;
            } else {
                // Move to next betting round
                hand.betting_round += 1;
                hand.players_acted = 0;
                hand.current_bet = 0;
                
                // Reset player bets for new round
                let mut seat = 0_u8;
                loop {
                    if seat >= table.max_players {
                        break;
                    }
                    
                    let mut player: Player = world.read_model((table_id, seat));
                    if player.is_active {
                        player.current_bet = 0;
                        world.write_model(@player);
                    }
                    seat += 1;
                };
            }
            
            world.write_model(@hand);
        }
    }
}