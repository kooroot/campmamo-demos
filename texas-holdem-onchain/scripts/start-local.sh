#!/bin/bash

# Texas Hold'em Onchain - Local Development Start Script

echo "🎮 Texas Hold'em Onchain - Starting Local Environment"
echo "====================================================="

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Check if required tools are installed
check_command() {
    if ! command -v $1 &> /dev/null; then
        echo -e "${RED}❌ $1 is not installed!${NC}"
        echo "Please install $1 first:"
        echo "  $2"
        exit 1
    else
        echo -e "${GREEN}✅ $1 is installed${NC}"
    fi
}

echo -e "\n${YELLOW}Checking dependencies...${NC}"
check_command "katana" "curl -L https://install.dojoengine.org | bash && dojoup"
check_command "sozo" "curl -L https://install.dojoengine.org | bash && dojoup"
check_command "torii" "curl -L https://install.dojoengine.org | bash && dojoup"
check_command "scarb" "curl --proto '=https' --tlsv1.2 -sSf https://docs.swmansion.com/scarb/install.sh | sh"

# Navigate to project directory
cd "$(dirname "$0")/../texas-holdem" || exit

echo -e "\n${YELLOW}Starting Katana (Local StarkNet)...${NC}"
# Start Katana in background (new syntax without --disable-fee)
katana &
KATANA_PID=$!
echo "Katana PID: $KATANA_PID"

# Wait for Katana to start
echo "Waiting for Katana to start..."
sleep 5

echo -e "\n${YELLOW}Building contracts...${NC}"
sozo build

echo -e "\n${YELLOW}Deploying contracts...${NC}"
DEPLOY_OUTPUT=$(sozo migrate 2>&1)
echo "$DEPLOY_OUTPUT"

# Extract World Address
WORLD_ADDRESS=$(echo "$DEPLOY_OUTPUT" | grep -oE "World deployed at: 0x[0-9a-fA-F]+" | cut -d' ' -f4)
if [ -z "$WORLD_ADDRESS" ]; then
    WORLD_ADDRESS=$(echo "$DEPLOY_OUTPUT" | grep -oE "World: 0x[0-9a-fA-F]+" | cut -d' ' -f2)
fi

echo -e "\n${GREEN}World Address: $WORLD_ADDRESS${NC}"

# Save addresses to file for Unity
echo "{
  \"world\": \"$WORLD_ADDRESS\",
  \"rpc\": \"http://localhost:5050\",
  \"torii\": \"http://localhost:8080\"
}" > ../deployment.json

echo -e "\n${YELLOW}Starting Torii indexer...${NC}"
torii --world $WORLD_ADDRESS &
TORII_PID=$!
echo "Torii PID: $TORII_PID"

echo -e "\n${GREEN}===============================================${NC}"
echo -e "${GREEN}🎉 Local environment is ready!${NC}"
echo -e "${GREEN}===============================================${NC}"
echo ""
echo "Services running:"
echo "  - Katana (StarkNet): http://localhost:5050 (PID: $KATANA_PID)"
echo "  - Torii (Indexer): http://localhost:8080 (PID: $TORII_PID)"
echo "  - GraphQL: http://localhost:8080/graphql"
echo ""
echo "World Address: $WORLD_ADDRESS"
echo ""
echo "Deployment info saved to: deployment.json"
echo ""
echo -e "${YELLOW}Next steps:${NC}"
echo "1. Open Unity Hub"
echo "2. Open the unity-client project"
echo "3. In GameManager, set World Address to: $WORLD_ADDRESS"
echo "4. Press Play to start the game!"
echo ""
echo -e "${RED}Press Ctrl+C to stop all services${NC}"

# Function to cleanup on exit
cleanup() {
    echo -e "\n${YELLOW}Stopping services...${NC}"
    kill $KATANA_PID 2>/dev/null
    kill $TORII_PID 2>/dev/null
    echo -e "${GREEN}Services stopped${NC}"
    exit 0
}

# Set trap to cleanup on Ctrl+C
trap cleanup INT

# Keep script running
while true; do
    sleep 1
done