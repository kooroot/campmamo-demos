#!/bin/bash

# Quick test script for Texas Hold'em smart contracts

echo "🃏 Texas Hold'em - Quick Test Script"
echo "===================================="

# Contract actions address (will be updated after deployment)
ACTIONS_ADDRESS=${1:-"0x0"}
ACCOUNT_ADDRESS="0x03ee9e18edc71a6df30ac3aca2e0b02a198fbce19b7480a63a0d71cbd76652e0"

if [ "$ACTIONS_ADDRESS" = "0x0" ]; then
    echo "Usage: ./quick-test.sh [ACTIONS_ADDRESS]"
    echo "Get ACTIONS_ADDRESS from deployment output"
    exit 1
fi

echo "Using Actions Address: $ACTIONS_ADDRESS"
echo ""

# Test 1: Create a table
echo "1. Creating a table..."
sozo execute $ACTIONS_ADDRESS create_table \
    --calldata 6,10,20,400,2000 \
    --account $ACCOUNT_ADDRESS \
    --rpc-url http://localhost:5050

sleep 2

# Test 2: Join table
echo "2. Joining table (seat 0, buy-in 1000)..."
sozo execute $ACTIONS_ADDRESS join_table \
    --calldata 1,0,1000 \
    --account $ACCOUNT_ADDRESS \
    --rpc-url http://localhost:5050

sleep 2

# Test 3: Query table state
echo "3. Querying table state..."
sozo model get Table 1

echo ""
echo "Test complete! Check Unity client to see the table."