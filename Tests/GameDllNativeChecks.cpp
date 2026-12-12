#define COT_BOOTSTRAP_TEST
#include "../Packaging/GameDll/NativeBootstrap.cpp"
#include <iostream>

static unsigned checks=0;
void Check(bool value,const char* message){if(!value)throw std::runtime_error(message);++checks;}
template<class F>void Refused(F f,const char* message){bool refused=false;try{f();}catch(const std::exception&){refused=true;}Check(refused,message);}
int wmain(int argc,wchar_t** argv){
 try{
  Check(argc==6,"Expected fixture folder and four native DLLs.");Check(!cotgame::IsGame(),"Tests must never run under a game process name.");
  std::wstring root=argv[1];cotgame::MakeDirectories(root);std::wstring path=root+L"\\cache\\test-host.bin";
  const char bytes[]="isolated bootstrap cache fixture";auto digest=cotgame::BytesHash(bytes,sizeof(bytes));
  Refused([&]{cotgame::EnsureHost(path,bytes,sizeof(bytes),std::string(64,'0'));},"Bad embedded hash refused.");Check(GetFileAttributesW(path.c_str())==INVALID_FILE_ATTRIBUTES,"Bad hash creates no host file.");
  cotgame::EnsureHost(path,bytes,sizeof(bytes),digest);{cotgame::Handle lease(cotgame::VerifiedLease(path,digest));Check(lease.value!=INVALID_HANDLE_VALUE,"New host hash verified.");
   cotgame::EnsureHost(path,bytes,sizeof(bytes),digest);Check(!DeleteFileW(path.c_str())&&GetLastError()==ERROR_SHARING_VIOLATION,"Read lease denies deletion during launch.");}
  {cotgame::Handle output(CreateFileW(path.c_str(),GENERIC_WRITE,0,nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr));Check(output.value!=INVALID_HANDLE_VALUE,"Open fixture for corruption.");DWORD done;const char bad[]="bad";Check(WriteFile(output.value,bad,sizeof(bad),&done,nullptr)!=0,"Write fixture corruption.");}
  Refused([&]{cotgame::EnsureHost(path,bytes,sizeof(bytes),digest);},"Existing corrupt host preserved/refused.");
  {cotgame::Handle input(CreateFileW(path.c_str(),GENERIC_READ,0,nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr));Check(cotgame::FileHash(input.value)!=digest,"Corrupt host not overwritten.");Refused([&]{cotgame::VerifiedLease(path,digest);},"Locked host refused.");}
  std::wstring fileAsDir=root+L"\\ordinary-file";{cotgame::Handle file(CreateFileW(fileAsDir.c_str(),GENERIC_WRITE,0,nullptr,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,nullptr));Check(file.value!=INVALID_HANDLE_VALUE,"Create unrelated file fixture.");}
  Refused([&]{cotgame::MakeDirectories(fileAsDir);},"Unrelated file never replaced with directory.");
  for(int i=2;i<6;++i){HMODULE module=LoadLibraryW(argv[i]);Check(module!=nullptr,"Native DLL loads in harmless test process.");
   auto state=reinterpret_cast<LONG(*)()>(GetProcAddress(module,"CotGameDllStatus"));auto version=reinterpret_cast<const wchar_t*(*)()>(GetProcAddress(module,"CotGameDllVersion"));
   Check(state&&version,"Expected read-only native exports.");Check(state()==-1,"Wrong process rejects startup before extracting or launching.");Check(wcslen(version())>0,"Version export present.");FreeLibrary(module);
  }
  std::cout<<"Native bootstrap checks passed: "<<checks<<"; game access/activation: none\n";return 0;
 }catch(const std::exception& error){std::cerr<<error.what()<<"\n";return 1;}
}
