import { Eye, Cpu, HardDrive, MemoryStick, AlertTriangle } from 'lucide-react';

export function MonitorTargets() {
  return (
    <div className="space-y-3">
      {/* Monitor Target List */}
      <section className="bg-gradient-to-br from-purple-50 to-pink-50 rounded-lg p-3 border border-purple-100">
        <div className="flex items-center gap-1.5 mb-2">
          <div className="p-1 bg-purple-100 rounded">
            <Eye className="w-3 h-3 text-purple-600" />
          </div>
          <h2 className="text-xs font-semibold text-slate-800">감시 대상 목록</h2>
        </div>

        <div className="bg-white rounded-lg border border-purple-100 overflow-hidden">
          <div className="grid grid-cols-[60px_1fr_80px] gap-0 bg-purple-50 border-b border-purple-100 text-[10px]">
            <div className="px-2 py-1.5 font-medium text-slate-700 border-r border-purple-200">유형</div>
            <div className="px-2 py-1.5 font-medium text-slate-700 border-r border-purple-200">
              <div>이름</div>
              <div className="text-[9px] font-normal text-slate-500">(서비스/프로세스)</div>
            </div>
            <div className="px-2 py-1.5 font-medium text-slate-700">표시명</div>
          </div>
          
          <div className="px-2 py-1.5 border-b border-slate-100">
            <select className="w-full px-2 py-1 text-[10px] bg-white border border-slate-200 rounded focus:outline-none focus:ring-1 focus:ring-purple-500">
              <option>유형 선택</option>
            </select>
          </div>

          <div className="px-2 py-6 text-center text-slate-400">
            <Eye className="w-6 h-6 mx-auto mb-1 opacity-30" />
            <p className="text-[10px]">등록된 대상이 없습니다</p>
          </div>
        </div>
      </section>

      {/* Resource Alert Thresholds */}
      <section className="bg-gradient-to-br from-orange-50 to-amber-50 rounded-lg p-3 border border-orange-100">
        <div className="flex items-center gap-1.5 mb-2">
          <div className="p-1 bg-orange-100 rounded">
            <AlertTriangle className="w-3 h-3 text-orange-600" />
          </div>
          <h2 className="text-xs font-semibold text-slate-800">자원 경고 임계값</h2>
        </div>

        <div className="grid grid-cols-3 gap-2">
          {/* CPU */}
          <div className="bg-white rounded-lg p-2 border border-orange-100">
            <div className="flex items-center gap-1 mb-1.5">
              <div className="p-0.5 bg-blue-50 rounded">
                <Cpu className="w-2.5 h-2.5 text-blue-600" />
              </div>
              <span className="text-[10px] font-medium text-slate-700">CPU</span>
            </div>
            <div className="flex items-center gap-1">
              <input
                type="number"
                defaultValue="90"
                className="w-full px-1.5 py-1 bg-slate-50 border border-slate-200 rounded text-center font-semibold text-xs focus:outline-none focus:ring-1 focus:ring-blue-500"
              />
              <span className="text-[10px] text-slate-500">%</span>
            </div>
          </div>

          {/* Memory */}
          <div className="bg-white rounded-lg p-2 border border-orange-100">
            <div className="flex items-center gap-1 mb-1.5">
              <div className="p-0.5 bg-purple-50 rounded">
                <MemoryStick className="w-2.5 h-2.5 text-purple-600" />
              </div>
              <span className="text-[10px] font-medium text-slate-700">메모리</span>
            </div>
            <div className="flex items-center gap-1">
              <input
                type="number"
                defaultValue="85"
                className="w-full px-1.5 py-1 bg-slate-50 border border-slate-200 rounded text-center font-semibold text-xs focus:outline-none focus:ring-1 focus:ring-purple-500"
              />
              <span className="text-[10px] text-slate-500">%</span>
            </div>
          </div>

          {/* Disk */}
          <div className="bg-white rounded-lg p-2 border border-orange-100">
            <div className="flex items-center gap-1 mb-1.5">
              <div className="p-0.5 bg-green-50 rounded">
                <HardDrive className="w-2.5 h-2.5 text-green-600" />
              </div>
              <span className="text-[10px] font-medium text-slate-700">디스크</span>
            </div>
            <div className="flex items-center gap-1">
              <input
                type="number"
                defaultValue="90"
                className="w-full px-1.5 py-1 bg-slate-50 border border-slate-200 rounded text-center font-semibold text-xs focus:outline-none focus:ring-1 focus:ring-green-500"
              />
              <span className="text-[10px] text-slate-500">%</span>
            </div>
          </div>
        </div>

        <div className="mt-2 flex items-start gap-1.5">
          <input
            type="checkbox"
            id="auto-disable"
            className="mt-0.5 w-3 h-3 text-orange-600 bg-white border-slate-300 rounded focus:ring-orange-500"
          />
          <label htmlFor="auto-disable" className="text-[10px] text-slate-600">
            원격 재부팅 허용
          </label>
        </div>
      </section>
    </div>
  );
}