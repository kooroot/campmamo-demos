# Texas Hold'em Fully On-Chain Game

A complete implementation of Texas Hold'em poker as a fully on-chain Web3 game using Dojo Framework on StarkNet.

## 🎮 Features

### Core Game Mechanics
- ✅ **Complete Texas Hold'em Rules**: Full implementation of betting rounds (preflop, flop, turn, river)
- ✅ **Commit-Reveal Pattern**: Secure hole card management using cryptographic commitments
- ✅ **Multi-Table Support**: Create and manage multiple poker tables simultaneously
- ✅ **Flexible Betting**: Support for check, call, bet, raise, fold, and all-in actions
- ✅ **Blind Structure**: Automatic small/big blind posting with dealer rotation
- ✅ **Buy-in Management**: Configurable min/max buy-ins per table

### Smart Contract Architecture
- **Models**: Complete data structures for players, tables, hands, and tournaments
- **Actions**: Comprehensive betting actions and game flow management
- **Events**: Real-time game events for UI updates
- **Security**: Commit-reveal pattern for card privacy

## 📁 Project Structure

```
texas-holdem-onchain/
├── texas-holdem/
│   ├── src/
│   │   ├── models.cairo          # Game data models
│   │   ├── systems/
│   │   │   └── poker_actions.cairo  # Game logic and actions
│   │   └── lib.cairo              # Module exports
│   ├── Scarb.toml                 # Project configuration
│   └── dojo.json                  # Dojo configuration
└── README.md
```

## 🚀 Quick Start

### Prerequisites
- Dojo Framework installed
- Scarb package manager
- StarkNet development environment

### Installation

1. Clone the repository:
```bash
git clone <repository-url>
cd texas-holdem-onchain
```

2. Build the smart contracts:
```bash
cd texas-holdem
sozo build
```

3. Deploy to local Katana:
```bash
# Start Katana (local StarkNet node)
katana

# In another terminal, deploy contracts
sozo migrate
```

## 🎯 Game Flow

### 1. Create a Table
```cairo
create_table(
    max_players: 6,
    small_blind: 10,
    big_blind: 20,
    min_buy_in: 400,
    max_buy_in: 2000
)
```

### 2. Join Table
```cairo
join_table(
    table_id: u256,
    seat: 0-5,
    buy_in: 1000
)
```

### 3. Start Hand
```cairo
start_hand(table_id)
// Automatically posts blinds and deals cards
```

### 4. Commit Hole Cards
```cairo
// Players commit their hole cards hash
commit_hole_cards(table_id, commitment)
```

### 5. Betting Rounds
```cairo
// Available actions per round:
fold(table_id)
check(table_id)
call(table_id)
bet(table_id, amount)
raise_bet(table_id, amount)
all_in(table_id)
```

### 6. Community Cards
```cairo
reveal_flop(table_id)   // Shows 3 cards
reveal_turn(table_id)   // Shows 1 card
reveal_river(table_id)  // Shows 1 card
```

### 7. Showdown
```cairo
// Players reveal their hole cards
reveal_hole_cards(table_id, card1_suit, card1_rank, card2_suit, card2_rank, nonce)

// Determine winner
showdown(table_id)
```

## 🏗️ Smart Contract Models

### Player
- Table ID and seat position
- Chip count and current bet
- Hole card commitment (hash)
- Status flags (active, all-in, folded)
- Time bank for decisions

### Table
- Configuration (blinds, buy-ins, max players)
- Current player count
- Game state tracking

### Hand
- Deck seed for randomness
- Pot and betting information
- Dealer position and action tracking
- Community cards state
- Betting round progression

### Tournament
- Multi-table tournament support
- Buy-in and prize pool management
- Player registration tracking

## 🔒 Security Features

### Commit-Reveal Pattern
The game uses a commit-reveal pattern to keep hole cards secret:

1. **Commit Phase**: Players submit `hash(cards + nonce)`
2. **Play Phase**: Game proceeds with hidden cards
3. **Reveal Phase**: At showdown, players reveal cards with nonce
4. **Verification**: Contract verifies commitment matches revealed cards

### Anti-Cheat Measures
- Turn-based action validation
- Chip count verification
- Bet size validation
- Time limits per action

## 🎨 Planned Features

### Unity Client (Coming Soon)
- [ ] 3D poker table visualization
- [ ] Real-time multiplayer support
- [ ] Animation system for cards and chips
- [ ] Chat and emotes
- [ ] Mobile support

### Advanced Features
- [ ] Hand evaluation algorithm
- [ ] Side pot calculations for all-ins
- [ ] Tournament bracket system
- [ ] Sit & Go support
- [ ] Cash game statistics
- [ ] VIP system and rewards

### Economic Features
- [ ] Native token integration
- [ ] Rake system
- [ ] Staking mechanism
- [ ] NFT card backs and table themes

## 🛠️ Development

### Run Tests
```bash
scarb test
```

### Local Development
```bash
# Terminal 1: Run Katana
katana

# Terminal 2: Deploy and migrate
sozo build && sozo migrate

# Terminal 3: Run Torii indexer
torii
```

### Interact with Contracts
```bash
# Create a table
sozo execute texas_holdem-poker_actions create_table 6 10 20 400 2000

# Join table
sozo execute texas_holdem-poker_actions join_table <table_id> 0 1000

# Start hand
sozo execute texas_holdem-poker_actions start_hand <table_id>
```

## 📊 Architecture Overview

```
┌─────────────────────────────────────────┐
│           Unity Client (TBD)            │
│  - 3D Graphics                          │
│  - User Interface                       │
│  - Animation System                     │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│         Dojo Framework Layer            │
│  - Event System                         │
│  - State Management                     │
│  - GraphQL API (Torii)                  │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│      Cairo Smart Contracts              │
│  - Game Logic (poker_actions)           │
│  - Data Models                          │
│  - Commit-Reveal System                 │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│         StarkNet Blockchain             │
│  - Transaction Processing               │
│  - State Storage                        │
│  - Event Emission                       │
└─────────────────────────────────────────┘
```

## 🤝 Contributing

Contributions are welcome! Please feel free to submit pull requests.

## 📝 License

MIT License

## 🙏 Acknowledgments

- Dojo Framework team for the excellent game development framework
- StarkNet community for blockchain infrastructure
- Poker algorithm references and game design patterns

---

**Note**: This is an active development project. Some features like hand evaluation and Unity client are still in progress.