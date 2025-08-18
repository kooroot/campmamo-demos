#!/bin/bash

# Manual start script with the provided World Address

WORLD_ADDRESS="0x047d8818083ce65727ab2cb8f2ee8ad740e914ebb5779a84042f61248d279ea0"

echo "🎮 Texas Hold'em Onchain - Manual Start"
echo "========================================"
echo ""
echo "World Address: $WORLD_ADDRESS"
echo ""

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m'

# Step 1: Start Katana if not running
echo -e "${YELLOW}Step 1: Starting Katana...${NC}"
if ! pgrep -x "katana" > /dev/null; then
    katana &
    KATANA_PID=$!
    echo "Katana started (PID: $KATANA_PID)"
    sleep 3
else
    echo "Katana already running"
fi

# Step 2: Start Torii
echo -e "\n${YELLOW}Step 2: Starting Torii...${NC}"
if ! pgrep -x "torii" > /dev/null; then
    torii --world $WORLD_ADDRESS &
    TORII_PID=$!
    echo "Torii started (PID: $TORII_PID)"
else
    echo "Torii already running"
fi

# Save config for Unity
echo "{
  \"world\": \"$WORLD_ADDRESS\",
  \"rpc\": \"http://localhost:5050\",
  \"torii\": \"http://localhost:8080\"
}" > ../deployment.json

echo -e "\n${GREEN}===============================================${NC}"
echo -e "${GREEN}🎉 Services are ready!${NC}"
echo -e "${GREEN}===============================================${NC}"
echo ""
echo "Services:"
echo "  - Katana: http://localhost:5050"
echo "  - Torii: http://localhost:8080"
echo "  - GraphQL: http://localhost:8080/graphql"
echo ""
echo "World Address: $WORLD_ADDRESS"
echo ""
echo -e "${YELLOW}Next steps:${NC}"
echo "1. Open Unity project"
echo "2. The World Address is already configured in WorldManager.cs"
echo "3. Press Play!"
echo ""
echo -e "${RED}Press Ctrl+C to stop services${NC}"

# Cleanup function
cleanup() {
    echo -e "\n${YELLOW}Stopping services...${NC}"
    pkill katana 2>/dev/null
    pkill torii 2>/dev/null
    echo -e "${GREEN}Services stopped${NC}"
    exit 0
}

trap cleanup INT

# Keep running
while true; do
    sleep 1
done