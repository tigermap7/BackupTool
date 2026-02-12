# BackupTool

📦 강력하고 사용하기 쉬운 Windows 백업 도구

## ✨ 주요 기능

- 📁 **다중 폴더 백업**: 여러 폴더를 하나의 ZIP 파일로 압축
- 🚫 **스마트 제외**: node_modules, .git 등 불필요한 폴더 자동 제외
- ⏰ **자동 백업 스케줄**: 매일/매주/매월 자동 백업
- 🔋 **절전 방지**: 백업 중 시스템 절전 모드 자동 방지
- ⚡ **즉시 중지 가능**: 대용량 파일 처리 중에도 즉시 취소 가능
- 📊 **실시간 진행률**: 파일 단위 및 퍼센트 진행률 표시
- 📜 **자동 스크롤 로그**: 백업 로그 자동 스크롤
- 🎨 **다크/라이트 모드**: 테마 전환 지원
- 💾 **중복 백업 감지**: 동일한 내용의 백업 방지
- ☁️ **Google Drive 업로드** (선택사항): 백업 파일 자동 업로드

## 🚀 사용 방법

### 기본 사용

1. **BackupTool.exe** 실행
2. **백업할 폴더 추가**: `+ 폴더 추가` 버튼 클릭
3. **백업 저장 위치 선택**: 백업 파일이 저장될 폴더 선택
4. **▶ 지금 백업 실행** 클릭

### 자동 백업 설정

1. **⏰ 자동 백업** 섹션에서 `자동 백업 활성화` 체크
2. 백업 주기 선택 (매일/매주/매월)
3. 백업 시간 설정
4. **💾 설정 저장** 클릭

### 제외 폴더 설정

기본적으로 다음 폴더들은 자동으로 제외됩니다:
- `node_modules`, `.git`, `.svn`
- `__pycache__`, `.vs`, `.vscode`
- `bin`, `obj`, `.idea`
- `target`, `build`, `dist`
- `.next`, `.nuxt`, `coverage`, `.cache`
- `tmp`, `temp`

추가로 제외할 폴더가 있다면 **🚫 제외 폴더 패턴** 섹션에서 추가할 수 있습니다.

## 🔧 기술 스택

- **.NET 8.0** (WPF)
- **C#**
- **XAML** (UI)
- **MVVM** 패턴
- **Google Drive API** (선택사항)

## 🌲 Git Flow 브랜치 전략

이 프로젝트는 **Git Flow** 워크플로우를 따릅니다.

### 브랜치 구조
- `main`: 프로덕션 릴리스 (v1.0, v1.1, ...)
- `develop`: 다음 릴리스 개발
- `feature/*`: 새 기능 개발
- `release/*`: 릴리스 준비
- `hotfix/*`: 긴급 수정

자세한 내용은 [CONTRIBUTING.md](CONTRIBUTING.md)를 참고하세요.

## 📋 시스템 요구사항

- Windows 10 이상
- .NET 8.0 Runtime

## 🎯 버전 정보

### v1.0 (2026-02-11) - Initial Release

**핵심 기능:**
- ✅ 다중 폴더 백업 (ZIP 압축)
- ✅ 스마트 폴더 제외 (node_modules, .git 등)
- ✅ 자동 백업 스케줄 (매일/매주/매월)
- ✅ 실시간 진행률 표시
- ✅ 다크/라이트 테마

**백업 관리:**
- ✅ 백업 중지 기능 (즉시 반응)
- ✅ 중복 백업 감지 및 경고
- ✅ 파일 해시 기반 변경 사항 추적
- ✅ 제외 폴더 커스터마이징
- ✅ 자동 설정 저장

**사용성 개선:**
- ✅ 시스템 절전 방지 (백업 중 모니터 꺼져도 계속 진행)
- ✅ 대용량 파일 진행 상황 표시
- ✅ 3초마다 자동 진행률 업데이트
- ✅ 로그 자동 스크롤

**클라우드 (선택사항):**
- ✅ Google Drive 업로드 지원

## ⚠️ 면책 조항

**이 프로젝트는 개인용으로 제작되었습니다.**

- ❌ **어떠한 보증도 제공하지 않습니다**
- ❌ **데이터 손실, 시스템 오류 등에 대한 책임을 지지 않습니다**
- ❌ **프로덕션 환경이나 중요한 데이터에 사용하기 전에 충분히 테스트하세요**
- ✅ **백업의 안전성을 확인하고 여러 장소에 보관하는 것을 권장합니다**
- ✅ **소스 코드를 검토하고 자신의 책임 하에 사용하세요**

**사용 시 주의사항:**
- 중요한 데이터는 반드시 여러 곳에 백업하세요
- 백업 파일이 정상적으로 생성되었는지 확인하세요
- 복원 테스트를 정기적으로 수행하세요

## 📝 라이선스

이 프로젝트는 **MIT License**로 배포됩니다.

```
MIT License

Copyright (c) 2026 BackupTool

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

**간단히 말하면:**
- ✅ 자유롭게 사용, 수정, 배포 가능
- ✅ 개인/상업적 용도 모두 가능
- ❌ 저작권 표시 필요
- ❌ 개발자는 어떠한 책임도 지지 않음

---

**Made with ❤️ for personal use - Use at your own risk!**
