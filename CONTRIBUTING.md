# Git Flow 워크플로우

이 프로젝트는 **Git Flow** 브랜치 전략을 사용합니다.

## 📋 브랜치 구조

### 주요 브랜치
- `main`: 프로덕션 릴리스 브랜치 (항상 안정적인 상태)
- `develop`: 다음 릴리스를 위한 개발 브랜치

### 보조 브랜치
- `feature/*`: 새로운 기능 개발
- `release/*`: 릴리스 준비
- `hotfix/*`: 프로덕션 긴급 수정

## 🔄 워크플로우

### 1. 새 기능 개발 (Feature)

```bash
# develop 브랜치에서 시작
git checkout develop
git pull origin develop

# 새 기능 브랜치 생성
git checkout -b feature/기능명

# 개발 작업...
git add .
git commit -m "feat: 기능 설명"

# develop으로 머지
git checkout develop
git merge --no-ff feature/기능명
git push origin develop

# 기능 브랜치 삭제
git branch -d feature/기능명
```

### 2. 릴리스 준비 (Release)

```bash
# develop에서 릴리스 브랜치 생성
git checkout develop
git checkout -b release/1.1.0

# 버전 번호 업데이트, 버그 수정 등...
git commit -m "chore: bump version to 1.1.0"

# main으로 머지
git checkout main
git merge --no-ff release/1.1.0
git tag -a v1.1.0 -m "Release v1.1.0"
git push origin main --tags

# develop으로도 머지
git checkout develop
git merge --no-ff release/1.1.0
git push origin develop

# 릴리스 브랜치 삭제
git branch -d release/1.1.0
```

### 3. 긴급 수정 (Hotfix)

```bash
# main에서 핫픽스 브랜치 생성
git checkout main
git checkout -b hotfix/1.0.1

# 버그 수정...
git commit -m "fix: 긴급 버그 수정"

# main으로 머지
git checkout main
git merge --no-ff hotfix/1.0.1
git tag -a v1.0.1 -m "Hotfix v1.0.1"
git push origin main --tags

# develop으로도 머지
git checkout develop
git merge --no-ff hotfix/1.0.1
git push origin develop

# 핫픽스 브랜치 삭제
git branch -d hotfix/1.0.1
```

## 📝 커밋 메시지 규칙

```
<type>: <subject>

<body>

<footer>
```

### Type
- `feat`: 새로운 기능
- `fix`: 버그 수정
- `docs`: 문서 변경
- `style`: 코드 포맷팅 (기능 변경 없음)
- `refactor`: 코드 리팩토링
- `test`: 테스트 추가/수정
- `chore`: 빌드, 설정 파일 수정

### 예시
```
feat: 백업 중 시스템 절전 방지 기능 추가

Windows API를 사용하여 백업 중 시스템이 절전 모드로
전환되는 것을 방지합니다.

Closes #123
```

## 🏷️ 버전 관리 (Semantic Versioning)

```
MAJOR.MINOR.PATCH
```

- **MAJOR**: 하위 호환성이 깨지는 변경
- **MINOR**: 하위 호환성을 유지하는 기능 추가
- **PATCH**: 하위 호환성을 유지하는 버그 수정

예시:
- `1.0.0` → `1.1.0`: 새 기능 추가
- `1.1.0` → `1.1.1`: 버그 수정
- `1.1.1` → `2.0.0`: 주요 변경 (Breaking Change)

## 🎯 현재 상태

- **main**: v1.0 (프로덕션)
- **develop**: 다음 릴리스 개발 중
