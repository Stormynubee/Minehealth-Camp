import {profile,useData} from '../store'
export function useProfile(){useData();return {profile:profile(),refresh:async()=>true}}
