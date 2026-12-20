import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/toast.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../models/session.dart';
import '../state/providers.dart';
import 'shop_widgets.dart';

class TeamScreen extends ConsumerWidget {
  const TeamScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final team = ref.watch(teamProvider);
    final session = ref.watch(authControllerProvider).session;
    final canAdd = session?.can('user.create') ?? false;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.team),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      floatingActionButton: canAdd
          ? FloatingActionButton.extended(
              onPressed: () => _addMember(context, ref),
              icon: const Icon(Icons.person_add_alt_1_outlined),
              label: Text(l10n.addTeamMember),
            )
          : null,
      body: ReadingColumn(child: team.when(
        loading: () => const ListSkeleton(),
        error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
        data: (members) {
          final staff = members.where((m) => m.userType != 'Customer').toList();
          if (staff.isEmpty) {
            return EmptyState(icon: Icons.groups_outlined, title: l10n.noTeamYet, hint: l10n.noTeamYetHint);
          }

          return RefreshIndicator(
            onRefresh: () async => ref.invalidate(teamProvider),
            child: ListView.separated(
              padding: const EdgeInsets.fromLTRB(16, 4, 16, 96),
              itemCount: staff.length + 1,
              separatorBuilder: (_, _) => const SizedBox(height: 8),
              itemBuilder: (context, i) {
                if (i == 0) {
                  return Padding(
                    padding: const EdgeInsets.fromLTRB(4, 4, 4, 8),
                    child: Text(l10n.teamHint, style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                  );
                }
                return _MemberTile(member: staff[i - 1], isSelf: staff[i - 1].userId == session?.user.userId);
              },
            ),
          );
        },
      )),
    );
  }

  Future<void> _addMember(BuildContext context, WidgetRef ref) async {
    final added = await showModalBottomSheet<TeamMember>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => const _AddMemberSheet(),
    );

    if (added == null || !context.mounted) return;
    ref.invalidate(teamProvider);
    showToast(title: context.l10n.teamMemberAdded(added.fullName), icon: Icons.person_add_alt_1_outlined);
  }
}

class _MemberTile extends ConsumerWidget {
  const _MemberTile({required this.member, required this.isSelf});

  final TeamMember member;
  final bool isSelf;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final canEdit = (ref.watch(authControllerProvider).session?.can('user.update') ?? false) && !isSelf;

    return Card(
      child: ListTile(
        leading: CircleAvatar(
          backgroundColor: member.isActive ? AppColors.forest : AppColors.line,
          child: Text(
            member.fullName.trim().isEmpty ? '?' : member.fullName.trim()[0].toUpperCase(),
            style: TextStyle(color: member.isActive ? Colors.white : AppColors.muted, fontWeight: FontWeight.w600),
          ),
        ),
        title: Text(member.fullName, style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text('${member.contact} · @${member.userName}', maxLines: 1, overflow: TextOverflow.ellipsis),
        trailing: canEdit
            ? Switch(
                value: member.isActive,
                onChanged: (value) async {
                  try {
                    await ref.read(storefrontServiceProvider).setActive(member, value);
                    ref.invalidate(teamProvider);
                  } catch (error) {
                    if (context.mounted) {
                      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
                    }
                  }
                },
              )
            : (member.isActive ? null : Text(l10n.inactive, style: const TextStyle(color: AppColors.muted, fontSize: 12))),
      ),
    );
  }
}

class _AddMemberSheet extends ConsumerStatefulWidget {
  const _AddMemberSheet();

  @override
  ConsumerState<_AddMemberSheet> createState() => _AddMemberSheetState();
}

class _AddMemberSheetState extends ConsumerState<_AddMemberSheet> {
  final _formKey = GlobalKey<FormState>();
  final _name = TextEditingController();
  final _userName = TextEditingController();
  final _contact = TextEditingController();
  final _password = TextEditingController();

  int? _roleId;
  int _branchId = 0;
  bool _userNameEdited = false;
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _name.dispose();
    _userName.dispose();
    _contact.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate() || _roleId == null) {
      if (_roleId == null) setState(() => _error = context.l10n.chooseRole);
      return;
    }

    setState(() {
      _busy = true;
      _error = null;
    });

    final contact = _contact.text.trim();
    final isEmail = contact.contains('@');

    try {
      final member = await ref.read(storefrontServiceProvider).addMember(
            userName: _userName.text.trim(),
            fullName: _name.text.trim(),
            email: isEmail ? contact : null,
            phone: isEmail ? null : contact,
            password: _password.text,
            homeBranchId: _branchId,
            roleId: _roleId!,
          );
      if (mounted) Navigator.of(context).pop(member);
    } on ApiException catch (error) {
      setState(() {
        _busy = false;
        _error = error.fieldErrors.values.firstOrNull ?? error.localized(context);
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final roles = ref.watch(rolesProvider);
    final branches = ref.watch(authControllerProvider).session?.branches ?? const [];

    return Padding(
      padding: EdgeInsets.fromLTRB(24, 0, 24, 24 + MediaQuery.viewInsetsOf(context).bottom),
      child: SingleChildScrollView(
        child: Form(
          key: _formKey,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  Expanded(child: Text(l10n.addTeamMember, style: theme.textTheme.titleLarge)),
                  const SheetClose(),
                ],
              ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _name,
                textCapitalization: TextCapitalization.words,
                textInputAction: TextInputAction.next,
                decoration: InputDecoration(label: requiredLabel(l10n.personName)),
                validator: (v) => (v == null || v.trim().isEmpty) ? l10n.enterYourName : null,
                onChanged: (v) {
                  if (!_userNameEdited) _userName.text = _propose(v);
                },
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _userName,
                autocorrect: false,
                textInputAction: TextInputAction.next,
                decoration: InputDecoration(label: requiredLabel(l10n.userName), prefixText: '@'),
                onChanged: (_) => _userNameEdited = true,
                validator: (v) => (v == null || v.trim().isEmpty) ? l10n.enterUserName : null,
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _contact,
                keyboardType: TextInputType.emailAddress,
                autocorrect: false,
                textInputAction: TextInputAction.next,
                decoration: InputDecoration(label: requiredLabel(l10n.phoneOrEmail)),
                validator: (v) => (v == null || v.trim().isEmpty) ? l10n.enterPhoneOrEmail : null,
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _password,
                autocorrect: false,
                textInputAction: TextInputAction.done,
                decoration: InputDecoration(label: requiredLabel(l10n.password), helperText: l10n.passwordHint),
                validator: (v) => (v == null || v.length < 8) ? l10n.passwordHint : null,
              ),
              const SizedBox(height: 12),
              roles.when(
                loading: () => const LinearProgressIndicator(minHeight: 2),
                error: (error, _) => Text(describeError(context, error), style: TextStyle(color: theme.colorScheme.error)),
                data: (list) => DropdownButtonFormField<int>(
                  initialValue: _roleId,
                  decoration: InputDecoration(label: requiredLabel(l10n.role)),
                  items: [
                    for (final role in list.where((r) => r.roleCode != 'Customer'))
                      DropdownMenuItem(value: role.roleId, child: Text(roleLabel(l10n, role.roleCode))),
                  ],
                  onChanged: (v) => setState(() {
                    _roleId = v;
                    _error = null;
                  }),
                ),
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: _branchId,
                decoration: InputDecoration(labelText: l10n.homeBranch),
                items: [
                  DropdownMenuItem(value: 0, child: Text(l10n.everyBranch)),
                  for (final branch in branches) DropdownMenuItem(value: branch.branchId, child: Text(context.pick(branch.name, branch.nameBn))),
                ],
                onChanged: (v) => setState(() => _branchId = v ?? 0),
              ),
              if (_error != null) ...[
                const SizedBox(height: 12),
                Text(_error!, style: TextStyle(color: theme.colorScheme.error)),
              ],
              const SizedBox(height: 20),
              FilledButton(
                onPressed: _busy ? null : _save,
                style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(50)),
                child: _busy
                    ? const SizedBox(height: 20, width: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                    : Text(l10n.add),
              ),
            ],
          ),
        ),
      ),
    );
  }

  static String _propose(String name) =>
      name.trim().toLowerCase().replaceAll(RegExp(r'[^a-z0-9]+'), '.').replaceAll(RegExp(r'^\.+|\.+$'), '');
}
