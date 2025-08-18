# Texas Hold'em Onchain - 실행 가이드

## 📋 필요한 도구들

### 1. 개발 환경
- **Scarb** (Cairo 패키지 매니저): v2.6.3+
- **Dojo**: v0.7.0+
- **Unity**: 2022.3 LTS 이상
- **Node.js**: v18+

### 2. 설치 명령어

```bash
# Dojo 설치
curl -L https://install.dojoengine.org | bash
dojoup

# Scarb 설치 (Cairo 패키지 매니저)
curl --proto '=https' --tlsv1.2 -sSf https://docs.swmansion.com/scarb/install.sh | sh
```

## 🚀 실행 단계

### Step 1: 로컬 블록체인 시작 (Katana)

```bash
# 터미널 1 - Katana (로컬 StarkNet 노드) 실행
cd texas-holdem-onchain/texas-holdem
katana --disable-fee --allowed-origins "*"
```

⚠️ **중요**: 이 터미널은 계속 실행 상태로 둬야 합니다!

Katana가 시작되면 다음과 같은 정보가 표시됩니다:
```
PREFUNDED ACCOUNTS
==================
Account #0:
  Address: 0x03ee9e18edc71a6df30ac3aca2e0b02a198fbce19b7480a63a0d71cbd76652e0
  Private key: 0x0300001800000000300000180000000000030000000000003006001800006600
```

### Step 2: 스마트 컨트랙트 배포 (Sozo)

```bash
# 터미널 2 - 새 터미널을 열고
cd texas-holdem-onchain/texas-holdem

# 컨트랙트 빌드
sozo build

# 로컬 체인에 배포
sozo migrate apply

# 배포 확인
sozo model get Player
```

배포 후 출력되는 정보를 저장하세요:
```
World Address: 0x... (이 주소를 복사)
Actions Address: 0x... (이 주소를 복사)
```

### Step 3: Torii 인덱서 실행

```bash
# 터미널 3 - 새 터미널을 열고
cd texas-holdem-onchain/texas-holdem

# Torii 인덱서 시작 (GraphQL/WebSocket 제공)
torii --world [World Address] --allowed-origins "*"
```

Torii는 다음 엔드포인트를 제공합니다:
- GraphQL: http://localhost:8080/graphql
- WebSocket: ws://localhost:8080/ws

### Step 4: Unity 클라이언트 실행

1. **Unity Hub 열기**
   - Unity Hub를 실행
   - "Open" → "Add project from disk" 클릭
   - `texas-holdem-onchain/unity-client` 폴더 선택

2. **프로젝트 설정**
   - Unity 2022.3 LTS로 프로젝트 열기
   - Package Manager에서 필요한 패키지 확인:
     - TextMeshPro
     - Input System (새 입력 시스템)

3. **Dojo 설정 업데이트**
   ```
   Unity 에디터에서:
   1. GameManager 오브젝트 선택
   2. Inspector에서 Dojo Configuration 섹션 찾기
   3. 다음 값 입력:
      - World Address: [Step 2에서 복사한 주소]
      - Actions Address: [Step 2에서 복사한 주소]
      - RPC URL: http://localhost:5050
      - Torii URL: http://localhost:8080
   ```

4. **씬 실행**
   - `Assets/Scenes/MainMenu.unity` 씬 열기
   - Play 버튼 클릭 (▶️)

## 🎯 게임 플레이 방법

### 1. 계정 생성
- 게임 시작 시 자동으로 Burner 계정 생성
- 가스비 없이 플레이 가능

### 2. 테이블 생성
- Main Menu → Play → Create Table
- 설정값 입력:
  - Max Players: 6
  - Small Blind: 10
  - Big Blind: 20
  - Min Buy-in: 400
  - Max Buy-in: 2000

### 3. 게임 참여
- 빈 좌석 클릭
- Buy-in 금액 선택
- Join 클릭

### 4. 게임 진행
- 2명 이상 참여 시 게임 시작
- 베팅 액션: Fold, Check, Call, Bet, Raise, All-in
- 타이머: 30초 내 액션 선택

## 🔧 문제 해결

### 오류: "Connection Failed"
```bash
# 모든 서비스가 실행 중인지 확인
ps aux | grep katana
ps aux | grep torii

# 포트 확인
lsof -i :5050  # Katana
lsof -i :8080  # Torii
```

### 오류: "Contract not found"
```bash
# 재배포
cd texas-holdem-onchain/texas-holdem
sozo clean
sozo build
sozo migrate apply
```

### Unity 에러: "Dojo SDK not found"
```bash
# Unity 프로젝트에서
cd unity-client
npm install @dojoengine/unity

# 또는 Package Manager에서
# Add package from git URL:
# https://github.com/dojoengine/dojo.unity.git
```

## 📊 모니터링

### 블록체인 상태 확인
```bash
# 계정 잔액 확인
starkli balance [address] --rpc http://localhost:5050

# 트랜잭션 확인
starkli transaction [tx_hash] --rpc http://localhost:5050
```

### GraphQL 쿼리 테스트
```bash
# Torii GraphQL 엔드포인트 테스트
curl http://localhost:8080/graphql \
  -H "Content-Type: application/json" \
  -d '{"query":"{ tables { edges { node { id maxPlayers currentPlayers } } } }"}'
```

## 🎮 멀티플레이어 테스트

### 로컬에서 여러 플레이어 테스트
1. Unity 에디터에서 첫 번째 클라이언트 실행
2. Build Settings → Build And Run으로 두 번째 클라이언트 빌드
3. 각각 다른 계정으로 같은 테이블 참여

### 네트워크 테스트
```bash
# ngrok으로 로컬 서버 공개 (선택사항)
ngrok http 5050  # Katana
ngrok http 8080  # Torii
```

## 📝 개발 모드 명령어

### 컨트랙트 수정 후
```bash
# 재빌드 및 배포
sozo build && sozo migrate apply

# 특정 함수 테스트
sozo execute [actions_address] create_table -c 6,10,20,400,2000
```

### Unity 디버깅
```csharp
// GameManager.cs에 디버그 로그 추가
Debug.Log($"Connecting to World: {worldAddress}");
Debug.Log($"Transaction sent: {tx.Hash}");
```

## 🚨 주의사항

1. **Katana는 항상 실행 상태 유지**
2. **World Address는 재배포 시 변경됨**
3. **Unity Play Mode 종료 시 Burner 계정 초기화**
4. **로컬 테스트넷은 재시작 시 초기화됨**

## 📚 추가 리소스

- [Dojo Book](https://book.dojoengine.org)
- [Unity Dojo SDK](https://github.com/dojoengine/dojo.unity)
- [StarkNet Documentation](https://docs.starknet.io)
- [Cairo Language](https://cairo-lang.org)

---

문제가 발생하면 다음을 확인하세요:
1. 모든 터미널 프로세스가 실행 중인지
2. 올바른 주소를 Unity에 입력했는지
3. 네트워크 포트가 열려있는지