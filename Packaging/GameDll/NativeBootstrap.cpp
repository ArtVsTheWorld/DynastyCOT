#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <shlobj.h>
#include <bcrypt.h>
#include <string>
#include <vector>
#include <stdexcept>
#include <cstdint>
#include <algorithm>
#include "GameDllIdentity.h"

namespace cotgame {
struct Handle {
 HANDLE value=nullptr;
 explicit Handle(HANDLE h=nullptr):value(h){}
 ~Handle(){if(value&&value!=INVALID_HANDLE_VALUE)CloseHandle(value);}
 Handle(const Handle&)=delete;Handle& operator=(const Handle&)=delete;
};
inline void Require(bool ok,const char* message){if(!ok)throw std::runtime_error(message);}
std::wstring Parent(const std::wstring& path){auto p=path.find_last_of(L"\\/");return p==std::wstring::npos?L"":path.substr(0,p);}
void NoLinks(const std::wstring& path){
 Require(path.size()>=3&&path[1]==L':'&&path[2]==L'\\',"Cache path must be a local absolute path.");
 for(auto current=path;current.size()>3;current=Parent(current)){
  DWORD attr=GetFileAttributesW(current.c_str());
  if(attr!=INVALID_FILE_ATTRIBUTES)Require(!(attr&FILE_ATTRIBUTE_REPARSE_POINT),"Linked cache paths are refused.");
  else {DWORD e=GetLastError();Require(e==ERROR_FILE_NOT_FOUND||e==ERROR_PATH_NOT_FOUND,"Cannot inspect cache path.");}
 }
}
void MakeDirectories(const std::wstring& path){
 NoLinks(path);DWORD attr=GetFileAttributesW(path.c_str());
 if(attr!=INVALID_FILE_ATTRIBUTES){Require((attr&FILE_ATTRIBUTE_DIRECTORY)!=0,"Cache directory is a file.");return;}
 auto parent=Parent(path);Require(parent.size()>=3&&parent!=path,"Invalid cache directory.");MakeDirectories(parent);
 if(!CreateDirectoryW(path.c_str(),nullptr))Require(GetLastError()==ERROR_ALREADY_EXISTS,"Cannot create cache directory.");NoLinks(path);
}
struct Hash {
 BCRYPT_ALG_HANDLE algorithm=nullptr;BCRYPT_HASH_HANDLE hash=nullptr;std::vector<UCHAR> object;
 Hash(){
  Require(BCryptOpenAlgorithmProvider(&algorithm,BCRYPT_SHA256_ALGORITHM,nullptr,0)>=0,"Cannot open SHA-256 provider.");
  DWORD size=0,done=0;Require(BCryptGetProperty(algorithm,BCRYPT_OBJECT_LENGTH,reinterpret_cast<PUCHAR>(&size),sizeof(size),&done,0)>=0,"Cannot size SHA-256 object.");object.resize(size);
  Require(BCryptCreateHash(algorithm,&hash,object.data(),size,nullptr,0,0)>=0,"Cannot create SHA-256 hash.");
 }
 ~Hash(){if(hash)BCryptDestroyHash(hash);if(algorithm)BCryptCloseAlgorithmProvider(algorithm,0);}
 void Add(const void* p,ULONG n){Require(BCryptHashData(hash,static_cast<PUCHAR>(const_cast<void*>(p)),n,0)>=0,"Cannot hash bytes.");}
 std::string Finish(){UCHAR bytes[32];Require(BCryptFinishHash(hash,bytes,sizeof(bytes),0)>=0,"Cannot finish SHA-256 hash.");const char* hex="0123456789abcdef";std::string value;for(auto b:bytes){value+=hex[b>>4];value+=hex[b&15];}return value;}
};
std::string BytesHash(const void* p,ULONG n){Hash h;h.Add(p,n);return h.Finish();}
std::string FileHash(HANDLE file){
 LARGE_INTEGER zero{};Require(SetFilePointerEx(file,zero,nullptr,FILE_BEGIN)!=0,"Cannot rewind host file.");Hash hash;UCHAR block[65536];DWORD got;
 do{Require(ReadFile(file,block,sizeof(block),&got,nullptr)!=0,"Cannot read host file.");if(got)hash.Add(block,got);}while(got);return hash.Finish();
}
HANDLE VerifiedLease(const std::wstring& path,const std::string& expected){
 NoLinks(path);Handle file(CreateFileW(path.c_str(),GENERIC_READ,FILE_SHARE_READ,nullptr,OPEN_EXISTING,FILE_FLAG_SEQUENTIAL_SCAN,nullptr));
 Require(file.value!=INVALID_HANDLE_VALUE,"Host file is missing, locked or inaccessible.");Require(FileHash(file.value)==expected,"Existing host integrity mismatch; preserve it and repair with the game closed.");HANDLE result=file.value;file.value=nullptr;return result;
}
// Content-addressed host executable. Never overwrite an existing cache file.
void EnsureHost(const std::wstring& path,const void* bytes,DWORD size,const std::string& expected){
 Require(size>0&&size<=128u*1024u*1024u,"Invalid embedded host length.");Require(BytesHash(bytes,size)==expected,"Embedded host integrity mismatch.");NoLinks(path);
 if(GetFileAttributesW(path.c_str())!=INVALID_FILE_ATTRIBUTES){Handle lease(VerifiedLease(path,expected));return;}
 DWORD error=GetLastError();Require(error==ERROR_FILE_NOT_FOUND||error==ERROR_PATH_NOT_FOUND,"Cannot inspect existing host file.");MakeDirectories(Parent(path));
 std::wstring temp=Parent(path)+L"\\cot-"+std::to_wstring(GetCurrentProcessId())+L"-"+std::to_wstring(GetTickCount64())+L".tmp";
 bool written=false;
 try{
  {Handle output(CreateFileW(temp.c_str(),GENERIC_WRITE,0,nullptr,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,nullptr));Require(output.value!=INVALID_HANDLE_VALUE,"Cannot create temporary host file.");written=true;
   DWORD count=0;Require(WriteFile(output.value,bytes,size,&count,nullptr)!=0&&count==size,"Cannot write complete host file.");Require(FlushFileBuffers(output.value)!=0,"Cannot flush host file.");}
  {Handle lease(VerifiedLease(temp,expected));}
  NoLinks(path);if(!MoveFileExW(temp.c_str(),path.c_str(),MOVEFILE_WRITE_THROUGH)){
   DWORD e=GetLastError();Require(e==ERROR_ALREADY_EXISTS||e==ERROR_FILE_EXISTS,"Cannot activate host file.");Handle lease(VerifiedLease(path,expected));
  }
  if(written)DeleteFileW(temp.c_str());
 }catch(...){if(written)DeleteFileW(temp.c_str());throw;}
}
bool IsGame(){wchar_t path[32768];DWORD n=GetModuleFileNameW(nullptr,path,32768);if(!n||n>=32768)return false;const wchar_t* name=wcsrchr(path,L'\\');return _wcsicmp(name?name+1:path,L"CollegeFB27.exe")==0;}

#ifndef COT_BOOTSTRAP_TEST
HMODULE own=nullptr;HANDLE guard=nullptr;volatile LONG state=0;
std::wstring ModuleRoot(){PWSTR local=nullptr;HRESULT hr=SHGetKnownFolderPath(FOLDERID_LocalAppData,KF_FLAG_DEFAULT,nullptr,&local);Require(SUCCEEDED(hr)&&local,"Cannot locate Local AppData.");std::wstring root(local);CoTaskMemFree(local);root+=L"\\Ace\\DynastyCOT\\" COT_STORAGE_MODULE;NoLinks(root);return root;}
void Note(const std::wstring& message){
 try{auto folder=ModuleRoot()+L"\\Logs";MakeDirectories(folder);auto text=L"[Game DLL " COT_VERSION L"] "+message+L"\r\n";OutputDebugStringW(text.c_str());
  int size=WideCharToMultiByte(CP_UTF8,0,text.data(),static_cast<int>(text.size()),nullptr,0,nullptr,nullptr);if(size<=0)return;std::string utf8(static_cast<size_t>(size),'\0');WideCharToMultiByte(CP_UTF8,0,text.data(),static_cast<int>(text.size()),utf8.data(),size,nullptr,nullptr);
  auto path=folder+L"\\game-dll-bootstrap.log";NoLinks(path);Handle log(CreateFileW(path.c_str(),FILE_APPEND_DATA,FILE_SHARE_READ|FILE_SHARE_WRITE,nullptr,OPEN_ALWAYS,FILE_ATTRIBUTE_NORMAL,nullptr));if(log.value==INVALID_HANDLE_VALUE)return;DWORD done;WriteFile(log.value,utf8.data(),static_cast<DWORD>(utf8.size()),&done,nullptr);
 }catch(...){}
}
DWORD WINAPI Worker(void*){
 try{
  Require(IsGame(),"Game executable identity changed.");FILETIME created,exited,kernel,user;Require(GetProcessTimes(GetCurrentProcess(),&created,&exited,&kernel,&user)!=0,"Cannot read game start time.");
  std::uint64_t fileTicks=(static_cast<std::uint64_t>(created.dwHighDateTime)<<32)|created.dwLowDateTime;std::uint64_t ticks=fileTicks+504911232000000000ull;
  std::wstring key=L"Local\\DynastyCOT.GameDll." COT_STORAGE_MODULE L"."+std::to_wstring(GetCurrentProcessId())+L"."+std::to_wstring(ticks);
  guard=CreateMutexW(nullptr,FALSE,key.c_str());Require(guard!=nullptr,"Cannot create per-game startup guard.");if(GetLastError()==ERROR_ALREADY_EXISTS){InterlockedExchange(&state,3);Note(L"Another game-DLL startup for this module already exists in this game process. Duplicate startup skipped; restart the game when changing versions.");return 0;}
  HRSRC resource=FindResourceW(own,MAKEINTRESOURCEW(101),RT_RCDATA);Require(resource!=nullptr,"Missing embedded module host.");HGLOBAL loaded=LoadResource(own,resource);DWORD size=SizeofResource(own,resource);const void* bytes=LockResource(loaded);Require(bytes!=nullptr,"Cannot read embedded module host.");
  auto root=ModuleRoot();auto folder=root+L"\\Runtime-" COT_VERSION L"\\GameDllHost";auto path=folder+L"\\COT-" COT_STORAGE_MODULE L"-" COT_HOST_HASH16 L".exe";
  Require(path.size()<248,"Local AppData path is too long for this .NET Framework helper; no helper was started.");EnsureHost(path,bytes,size,COT_HOST_SHA256);Handle lease(VerifiedLease(path,COT_HOST_SHA256));
  wchar_t executable[32768];DWORD length=GetModuleFileNameW(nullptr,executable,32768);Require(length>0&&length<32768,"Cannot resolve game executable.");
  std::wstring command=L"\""+path+L"\" --game "+std::to_wstring(GetCurrentProcessId())+L" "+std::to_wstring(ticks)+L" \""+std::wstring(executable,length)+L"\"";
  STARTUPINFOW startup{};startup.cb=sizeof(startup);startup.dwFlags=STARTF_USESHOWWINDOW;startup.wShowWindow=SW_HIDE;PROCESS_INFORMATION child{};
  Require(CreateProcessW(path.c_str(),command.data(),nullptr,nullptr,FALSE,CREATE_NO_WINDOW,nullptr,folder.c_str(),&startup,&child)!=0,"Could not start verified module host; check permissions/antivirus and the named cache path.");
  CloseHandle(child.hThread);CloseHandle(child.hProcess);InterlockedExchange(&state,2);Note(L"Verified module host started for PID "+std::to_wstring(GetCurrentProcessId())+L". Native feature readiness is separate. Host: "+path);return 0;
 }catch(const std::exception& error){InterlockedExchange(&state,-2);std::string message=error.what();Note(std::wstring(message.begin(),message.end())+L" Windows error="+std::to_wstring(GetLastError()));return 1;}
 catch(...){InterlockedExchange(&state,-3);Note(L"Unexpected bootstrap failure. No readiness confirmed.");return 1;}
}
#endif
}

#ifndef COT_BOOTSTRAP_TEST
extern "C" __declspec(dllexport) LONG CotGameDllStatus(){return InterlockedCompareExchange(&cotgame::state,0,0);}
extern "C" __declspec(dllexport) const wchar_t* CotGameDllVersion(){return COT_VERSION;}
BOOL WINAPI DllMain(HINSTANCE module,DWORD reason,LPVOID){
 if(reason==DLL_PROCESS_ATTACH){cotgame::own=module;
  // Keep thread notifications enabled: this DLL links the static CRT.
  if(!cotgame::IsGame()){InterlockedExchange(&cotgame::state,-1);return TRUE;}
  InterlockedExchange(&cotgame::state,1);HANDLE thread=CreateThread(nullptr,0,cotgame::Worker,nullptr,0,nullptr);
  if(thread)CloseHandle(thread);else InterlockedExchange(&cotgame::state,-4);
 }
 if(reason==DLL_PROCESS_DETACH&&cotgame::guard){CloseHandle(cotgame::guard);cotgame::guard=nullptr;}
 return TRUE;
}
#endif
